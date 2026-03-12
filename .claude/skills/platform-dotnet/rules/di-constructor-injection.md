---
title: Prefer Constructor Injection Over Service Locator
impact: HIGH
tags: [dependency-injection, service-locator, testability, dotnet]
---

## Prefer Constructor Injection Over Service Locator

Inject dependencies through the constructor. Never resolve services at runtime via `IServiceProvider.GetService<T>()` or `IServiceProvider.GetRequiredService<T>()` inside business logic — this is the Service Locator anti-pattern.

**Incorrect (service locator):**

```csharp
public class OrderService
{
    private readonly IServiceProvider _services;

    public OrderService(IServiceProvider services)
    {
        _services = services;
    }

    public async Task PlaceOrderAsync(PlaceOrderCommand cmd, CancellationToken ct)
    {
        // Hidden dependency — not visible in the constructor
        var repo = _services.GetRequiredService<IOrderRepository>();
        var emailService = _services.GetRequiredService<IEmailService>();

        var order = Order.Place(cmd);
        await repo.AddAsync(order, ct);
        await emailService.SendConfirmationAsync(order, ct);
    }
}
```

**Correct (constructor injection):**

```csharp
public class OrderService(
    IOrderRepository orderRepository,
    IEmailService emailService,
    ILogger<OrderService> logger)
{
    public async Task PlaceOrderAsync(PlaceOrderCommand cmd, CancellationToken ct)
    {
        var order = Order.Place(cmd);
        await orderRepository.AddAsync(order, ct);
        await emailService.SendConfirmationAsync(order, ct);
        logger.LogInformation("Order {OrderId} placed", order.Id);
    }
}
```

**Why it matters:**

Constructor injection makes all dependencies visible at the class boundary. This enables easy mocking in tests, catches missing registrations at startup (fail-fast), and makes the class's responsibilities obvious at a glance. Service locator hides dependencies, defers failures to runtime method calls, and makes testing require a real DI container.

**Guidelines:**
- Use primary constructor syntax (C# 12) for clean, concise injection
- If a class has more than 4-5 injected dependencies, consider splitting responsibilities
- The only valid use of `IServiceProvider` in business code is when you need to create a scope explicitly (`IServiceScopeFactory`) for background work
- For factory patterns, inject `Func<TService>` or `IServiceScopeFactory`, not `IServiceProvider`
