---
title: Run Validators via MediatR Pipeline Behavior
impact: HIGH
tags: [mediatr, pipeline, integration, aspnetcore, fluentvalidation]
---

## Run Validators via MediatR Pipeline Behavior

Register a `ValidationBehavior<TRequest, TResponse>` in the MediatR pipeline and scan validators from assembly. Do not manually call validators in handlers or controllers. Handlers receive pre-validated requests.

**Incorrect (manual validation call in each handler):**

```csharp
public class PlaceOrderHandler(
    IValidator<PlaceOrderCommand> validator,
    IOrderRepository repo,
    IUnitOfWork uow)
    : IRequestHandler<PlaceOrderCommand, Guid>
{
    public async Task<Guid> Handle(PlaceOrderCommand cmd, CancellationToken ct)
    {
        // Duplicated validation pattern in every handler
        await validator.ValidateAndThrowAsync(cmd, ct);

        var order = Order.Place(cmd.CustomerId, cmd.Items);
        await repo.AddAsync(order, ct);
        await uow.SaveChangesAsync(ct);
        return order.Id.Value;
    }
}
```

**Correct (pipeline behavior handles validation for all handlers):**

```csharp
// ValidationBehavior — see tech-cqrs/pipeline-validation-behavior for full implementation
public class ValidationBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        if (!validators.Any()) return await next();

        var context = new ValidationContext<TRequest>(request);
        var failures = (await Task.WhenAll(
            validators.Select(v => v.ValidateAsync(context, ct))))
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .ToList();

        if (failures.Count != 0) throw new ValidationException(failures);

        return await next();
    }
}

// Program.cs — one-time setup
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(Program).Assembly);
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
});

// Scan all validators from the application assembly
builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);

// Clean handler — no validation boilerplate
public class PlaceOrderHandler(IOrderRepository repo, IUnitOfWork uow)
    : IRequestHandler<PlaceOrderCommand, Guid>
{
    public async Task<Guid> Handle(PlaceOrderCommand cmd, CancellationToken ct)
    {
        // Input is guaranteed valid — focus on business logic
        var order = Order.Place(cmd.CustomerId, cmd.Items);
        await repo.AddAsync(order, ct);
        await uow.SaveChangesAsync(ct);
        return order.Id.Value;
    }
}
```

**Why it matters:**

Calling `ValidateAndThrowAsync` in handlers couples handlers to validator types and requires wiring validators explicitly. With the pipeline behavior and `AddValidatorsFromAssembly`, new validators are picked up automatically. Handlers stay focused on business logic. No validator is ever accidentally bypassed.

**Guidelines:**
- Use `AddValidatorsFromAssembly` for automatic discovery — no manual registration of individual validators
- The behavior is a no-op when no validator is registered for a request type — safe for queries without validators
- Order behaviors: `ValidationBehavior` → `TransactionBehavior` → handler (validate before opening transactions)
- Use `ValidateAndThrowAsync` directly only in edge cases outside the MediatR pipeline (e.g., background jobs)
