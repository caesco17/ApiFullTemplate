---
title: Use TypedResults for Minimal API Responses
impact: HIGH
tags: [typed-results, minimal-api, openapi, swagger, aspnetcore]
---

## Use TypedResults for Minimal API Responses

In Minimal APIs, return `TypedResults.Ok<T>()`, `TypedResults.Created<T>()`, `TypedResults.NotFound()` etc. instead of `Results.Ok()`. `TypedResults` preserves the response type for OpenAPI schema generation. `Results` (non-generic) returns `object` in OpenAPI docs.

**Incorrect (Results loses type information):**

```csharp
app.MapGet("/orders/{id}", async (Guid id, IOrderService svc, CancellationToken ct) =>
{
    var order = await svc.GetByIdAsync(id, ct);
    // Returns IResult — OpenAPI schema is 'object', not OrderDto
    return order is null ? Results.NotFound() : Results.Ok(order);
});
```

**Correct (TypedResults preserves schema):**

```csharp
app.MapGet("/orders/{id}", async Task<Results<Ok<OrderDto>, NotFound>>
    (Guid id, IOrderService svc, CancellationToken ct) =>
{
    var order = await svc.GetByIdAsync(id, ct);
    return order is null
        ? TypedResults.NotFound()
        : TypedResults.Ok(order);
});

// POST with Created
app.MapPost("/orders", async Task<Created<OrderDto>>
    ([FromBody] PlaceOrderCommand cmd, IMediator mediator, CancellationToken ct) =>
{
    var orderId = await mediator.Send(cmd, ct);
    var order = await mediator.Send(new GetOrderByIdQuery(orderId), ct);
    return TypedResults.Created($"/orders/{orderId}", order);
});
```

**Why it matters:**

`Results` (non-generic) produces `object` as the response type in OpenAPI/Swagger documentation, giving clients no contract to generate code from. `TypedResults` generates accurate strongly-typed schemas for every response status code, enabling client code generation, SDK generation, and accurate Swagger UI display.

**Guidelines:**
- Declare return type as `Task<Results<Ok<T>, NotFound, BadRequest<ProblemDetails>>>` to document all possible responses
- Use `TypedResults` for all Minimal API endpoints from the start — refactoring later is tedious
- In Controllers, use `ActionResult<T>` or typed `Ok(T)` / `NotFound()` / `Created(url, T)` — same principle
- The union `Results<T1, T2>` return type lists all possible response types for OpenAPI generation
