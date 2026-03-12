---
title: Declare Parameter Binding Sources Explicitly
impact: MEDIUM
tags: [model-binding, from-body, from-route, from-query, aspnetcore]
---

## Declare Parameter Binding Sources Explicitly

Always decorate controller parameters with `[FromBody]`, `[FromRoute]`, `[FromQuery]`, `[FromHeader]`, or `[FromServices]`. In Minimal APIs, ASP.NET Core infers binding from parameter types, but complex types from the body should be confirmed with `[FromBody]`. Explicit binding makes the contract unambiguous.

**Incorrect (implicit binding, ambiguous source):**

```csharp
// Controller — ASP.NET guesses binding source; breaks silently on refactoring
[HttpPut("{id}")]
public async Task<IActionResult> UpdateOrder(Guid id, UpdateOrderDto dto, CancellationToken ct)
{
    // Is 'id' from route? Is 'dto' from body or query string? Ambiguous.
    await _service.UpdateAsync(id, dto, ct);
    return NoContent();
}
```

**Correct (explicit binding):**

```csharp
// Controller — unambiguous contract
[HttpPut("{id}")]
public async Task<IActionResult> UpdateOrder(
    [FromRoute] Guid id,
    [FromBody] UpdateOrderDto dto,
    CancellationToken ct)
{
    await _service.UpdateAsync(id, dto, ct);
    return NoContent();
}

// Minimal API — binding inferred correctly by convention
app.MapPut("/orders/{id}", async (
    Guid id,                    // inferred from route
    [FromBody] UpdateOrderDto dto,  // explicit for clarity
    [FromQuery] bool notify,    // inferred from query string
    IOrderService svc,          // inferred as [FromServices]
    CancellationToken ct) =>
{
    await svc.UpdateAsync(id, dto, notify, ct);
    return TypedResults.NoContent();
});
```

**Why it matters:**

Implicit binding can fail silently — returning `null` values when the source changes (e.g., a property moved from route to query string). Explicit binding documents the HTTP contract, prevents ambiguous binding errors on complex types, and makes the endpoint self-documenting for code reviewers.

**Guidelines:**
- Use `[FromRoute]` for path parameters: `{id}`, `{tenantId}`
- Use `[FromBody]` for request bodies (POST/PUT/PATCH)
- Use `[FromQuery]` for optional filters and pagination: `?page=1&size=20`
- Use `[FromHeader]` for custom headers: correlation IDs, idempotency keys
- Use `[AsParameters]` in Minimal APIs to bind a record/class from multiple sources at once
