---
title: Define Repository Interfaces in the Domain Layer
impact: HIGH
tags: [repository, domain, infrastructure, dependency-inversion, ddd]
---

## Define Repository Interfaces in the Domain Layer

Define `IOrderRepository`, `ICustomerRepository` etc. interfaces in the domain or application layer. Implement them in the infrastructure layer. Domain and application logic depends only on the interface — never on EF Core, Dapper, or any persistence technology.

**Incorrect (concrete repository used in application layer):**

```csharp
// Infrastructure repository referenced directly in application handler
public class PlaceOrderHandler(
    OrderRepository orderRepository, // concrete EF Core class — wrong!
    AppDbContext dbContext)           // infrastructure in application layer — wrong!
{
    public async Task<Guid> Handle(PlaceOrderCommand cmd, CancellationToken ct)
    {
        var order = Order.Place(cmd.CustomerId, cmd.Items);
        await orderRepository.AddAsync(order, ct);
        await dbContext.SaveChangesAsync(ct); // leaks persistence detail
        return order.Id;
    }
}
```

**Correct (interface in domain, implementation in infrastructure):**

```csharp
// Domain layer — defines the contract
namespace OrderService.Domain.Repositories;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(OrderId id, CancellationToken ct);
    Task AddAsync(Order order, CancellationToken ct);
    Task<bool> ExistsAsync(OrderId id, CancellationToken ct);
}

// Infrastructure layer — EF Core implementation
namespace OrderService.Infrastructure.Persistence;

public class EfOrderRepository(AppDbContext dbContext) : IOrderRepository
{
    public async Task<Order?> GetByIdAsync(OrderId id, CancellationToken ct)
        => await dbContext.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id, ct);

    public async Task AddAsync(Order order, CancellationToken ct)
        => await dbContext.Orders.AddAsync(order, ct);

    public async Task<bool> ExistsAsync(OrderId id, CancellationToken ct)
        => await dbContext.Orders.AnyAsync(o => o.Id == id, ct);
}

// Registration
builder.Services.AddScoped<IOrderRepository, EfOrderRepository>();

// Application handler — depends only on domain interface
public class PlaceOrderHandler(IOrderRepository orderRepository, IUnitOfWork uow)
{
    public async Task<Guid> Handle(PlaceOrderCommand cmd, CancellationToken ct)
    {
        var order = Order.Place(cmd.CustomerId, cmd.Items);
        await orderRepository.AddAsync(order, ct);
        await uow.SaveChangesAsync(ct);
        return order.Id.Value;
    }
}
```

**Why it matters:**

Depending on concrete EF Core repositories in the application layer means unit tests require a real database (or complex EF Core in-memory setup). With interfaces, tests simply `Substitute.For<IOrderRepository>()` and control exactly what's returned. It also makes swapping from EF Core to Dapper (for specific queries) transparent to the application layer.

**Guidelines:**
- Repository interfaces live in `Domain/Repositories/` or `Application/Ports/`
- Repository methods operate on aggregates, not on DTOs or raw data
- Repository methods return `null` (or `Option<T>`) for "not found" — they don't throw `NotFoundException`
- Introduce `IUnitOfWork` to abstract `SaveChangesAsync()` from repository implementations
- Do not add finder methods to repositories that return partial data — use Dapper queries for read models
