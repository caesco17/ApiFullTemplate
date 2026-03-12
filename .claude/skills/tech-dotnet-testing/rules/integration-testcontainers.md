---
title: Use TestContainers for Real Database Integration Tests
impact: HIGH
tags: [testcontainers, integration-tests, database, docker, xunit]
---

## Use TestContainers for Real Database Integration Tests

Use `TestContainers` to spin up real database containers (PostgreSQL, SQL Server) for integration tests. Never use EF Core `UseInMemoryDatabase` — it doesn't enforce foreign key constraints, doesn't support raw SQL, and behaves differently from real databases.

**Incorrect (in-memory database gives false confidence):**

```csharp
// Test setup
public class OrderServiceTests
{
    private readonly AppDbContext _dbContext;

    public OrderServiceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("TestDb") // silently ignores FK constraints
            .Options;
        _dbContext = new AppDbContext(options);
    }

    [Fact]
    public async Task PlaceOrder_WithInvalidCustomerId_ShouldFail()
    {
        // This test passes with in-memory but would fail with a real DB
        // InMemory doesn't enforce foreign key constraints!
        var order = new Order { CustomerId = Guid.NewGuid() }; // non-existent customer
        await _dbContext.Orders.AddAsync(order);
        await _dbContext.SaveChangesAsync(); // succeeds — FK not enforced!
    }
}
```

**Correct (TestContainers with real SQL Server/Postgres):**

```csharp
// Shared fixture — one container per test class
public class DatabaseFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _sqlServer = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    public string ConnectionString { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        await _sqlServer.StartAsync();
        ConnectionString = _sqlServer.GetConnectionString();

        // Apply migrations against the real container
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;

        await using var dbContext = new AppDbContext(options);
        await dbContext.Database.MigrateAsync();
    }

    public Task DisposeAsync() => _sqlServer.DisposeAsync().AsTask();
}

public class OrderRepositoryTests(DatabaseFixture db) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task AddOrder_WithNonExistentCustomer_ThrowsForeignKeyException()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(db.ConnectionString).Options;

        await using var dbContext = new AppDbContext(options);
        var repo = new EfOrderRepository(dbContext);

        // Real FK constraint enforced
        var order = Order.Place(Guid.NewGuid(), []); // non-existent customer
        await repo.AddAsync(order, CancellationToken.None);

        await FluentActions.Awaiting(() => dbContext.SaveChangesAsync())
            .Should().ThrowAsync<DbUpdateException>()
            .WithInnerException<SqlException>()
            .Where(ex => ex.Number == 547); // FK violation error
    }
}
```

**Why it matters:**

EF Core InMemory silently ignores foreign key constraints, unique indexes, check constraints, and raw SQL commands. Tests that pass against InMemory routinely fail against real databases. TestContainers gives you a real database that mirrors production behavior exactly.

**Guidelines:**
- Use `IClassFixture<DatabaseFixture>` to share one container per test class (not per test)
- Apply migrations in `InitializeAsync()` — tests run against the real migration history
- Reset database state between tests using transactions (rollback) or table truncation
- Use `PostgreSqlBuilder` for services deployed to PostgreSQL, `MsSqlBuilder` for SQL Server
- TestContainers requires Docker — ensure Docker is available in your CI environment
