---
title: Use WebApplicationFactory for HTTP Integration Tests
impact: HIGH
tags: [integration-tests, webapplicationfactory, aspnetcore, http, xunit]
---

## Use WebApplicationFactory for HTTP Integration Tests

Create integration tests using `WebApplicationFactory<TProgram>` from `Microsoft.AspNetCore.Mvc.Testing`. Override services in `ConfigureWebHost` to swap real infrastructure. Test through real HTTP — middleware, auth, validation, and serialization all run.

**Incorrect (testing controller methods directly):**

```csharp
// Testing the action method directly — bypasses all middleware
[Fact]
public async Task PlaceOrder_ReturnsCreated()
{
    var controller = new OrdersController(_mockMediator.Object);
    controller.ControllerContext = new ControllerContext
    {
        HttpContext = new DefaultHttpContext()
    };

    var result = await controller.PlaceOrder(new PlaceOrderCommand(...), CancellationToken.None);

    // Authentication, authorization, model binding, validation, exception handling all skipped
    result.Should().BeOfType<OkObjectResult>();
}
```

**Correct (WebApplicationFactory runs real pipeline):**

```csharp
// Custom factory for integration tests
public class OrderApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _sqlServer = new MsSqlBuilder().Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            // Replace real DB with TestContainers instance
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.AddDbContext<AppDbContext>(opt =>
                opt.UseSqlServer(_sqlServer.GetConnectionString()));

            // Replace external services with test doubles
            services.RemoveAll<IEmailService>();
            services.AddSingleton<IEmailService, FakeEmailService>();
        });
    }

    public async Task InitializeAsync()
    {
        await _sqlServer.StartAsync();
        // Apply migrations
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }

    public new async Task DisposeAsync() => await _sqlServer.DisposeAsync();
}

// Integration tests — real HTTP pipeline
public class PlaceOrderTests(OrderApiFactory factory)
    : IClassFixture<OrderApiFactory>
{
    [Fact]
    public async Task PlaceOrder_WithValidRequest_Returns201Created()
    {
        var client = factory.CreateClient();
        // Add auth header for tests
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestJwtFactory.CreateToken("user-123"));

        var request = new PlaceOrderCommand(CustomerId: Guid.NewGuid(), Items: [...]);
        var response = await client.PostAsJsonAsync("/api/orders", request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var orderId = await response.Content.ReadFromJsonAsync<Guid>();
        orderId.Should().NotBeEmpty();
    }

    [Fact]
    public async Task PlaceOrder_WithoutAuth_Returns401()
    {
        var client = factory.CreateClient(); // no auth header
        var response = await client.PostAsJsonAsync("/api/orders", new PlaceOrderCommand(...));
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
```

**Why it matters:**

Testing controller action methods directly skips all ASP.NET Core middleware: authentication, authorization, model binding, validation filters, exception handling, and serialization. `WebApplicationFactory` runs through the real pipeline without a network, giving you high confidence that HTTP-level behavior is correct.

**Guidelines:**
- Use `IClassFixture<TFactory>` to share one factory per test class — avoids spinning up the app per test
- Override only the services that need swapping — leave real implementations for everything else
- Test unhappy paths (401, 422, 404) as well as the happy path
- Use `factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false })` to test redirects
- Add a `TestJwtFactory` that creates signed JWTs with configurable claims for auth testing
