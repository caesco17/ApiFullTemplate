---
title: Validate Commands via Pipeline Behavior
impact: HIGH
tags: [pipeline, validation, mediatr, fluentvalidation, cqrs]
---

## Validate Commands via Pipeline Behavior

Create a `ValidationBehavior<TRequest, TResponse>` that runs FluentValidation validators before the handler executes. Register it in the MediatR pipeline. Handlers receive pre-validated requests and do not perform input validation themselves.

**Incorrect (validation duplicated in every handler):**

```csharp
public class PlaceOrderHandler : IRequestHandler<PlaceOrderCommand, Guid>
{
    public async Task<Guid> Handle(PlaceOrderCommand cmd, CancellationToken ct)
    {
        // Duplicated in every handler — easy to forget on new ones
        var validator = new PlaceOrderCommandValidator();
        var result = await validator.ValidateAsync(cmd, ct);
        if (!result.IsValid)
            throw new ValidationException(result.Errors);

        // ... actual handler logic
    }
}
```

**Correct (pipeline behavior runs once for all handlers):**

```csharp
// Pipeline behavior — registered once, runs for every command/query with a registered validator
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

        if (failures.Count != 0)
            throw new ValidationException(failures);

        return await next();
    }
}

// Registration in Program.cs
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(Program).Assembly);
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
});

builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);

// Handler — no validation code needed
public class PlaceOrderHandler : IRequestHandler<PlaceOrderCommand, Guid>
{
    public async Task<Guid> Handle(PlaceOrderCommand cmd, CancellationToken ct)
    {
        // cmd is already validated — assume all inputs are valid
        var order = Order.Place(cmd.CustomerId, cmd.Items);
        await _repo.AddAsync(order, ct);
        await _uow.SaveChangesAsync(ct);
        return order.Id.Value;
    }
}
```

**Why it matters:**

Validation in every handler is duplicated boilerplate that developers forget on new handlers. A pipeline behavior guarantees validation runs for every command/query with a registered validator — zero per-handler overhead, zero possibility of bypassing validation.

**Guidelines:**
- Register `ValidationBehavior` before `TransactionBehavior` in the pipeline — validate before opening a transaction
- Use `IEnumerable<IValidator<TRequest>>` injection so the behavior is a no-op when no validator is registered
- Use `Task.WhenAll` to run all validators concurrently when there are multiple validators for a request
- The behavior applies to both commands and queries — validators for queries guard against invalid query parameters
- Map `ValidationException` to 422 in the global exception handler (see `tech-aspnet` and `tech-fluentvalidation`)
