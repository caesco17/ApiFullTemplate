---
title: Validate Models via Filter, Not in Every Action
impact: MEDIUM
tags: [validation, model-state, filters, dry, aspnetcore]
---

## Validate Models via Filter, Not in Every Action

Use `[ApiController]` attribute (auto-validates `ModelState` and returns 400) or a global action filter for model validation. Never write `if (!ModelState.IsValid) return BadRequest(...)` in every action method.

**Incorrect (duplicated validation in every action):**

```csharp
[HttpPost]
public async Task<IActionResult> Create([FromBody] CreateOrderDto dto, CancellationToken ct)
{
    if (!ModelState.IsValid) // duplicated in every action
        return BadRequest(ModelState);

    var result = await _service.CreateAsync(dto, ct);
    return Ok(result);
}

[HttpPut("{id}")]
public async Task<IActionResult> Update(Guid id, [FromBody] UpdateOrderDto dto, CancellationToken ct)
{
    if (!ModelState.IsValid) // again
        return BadRequest(ModelState);

    await _service.UpdateAsync(id, dto, ct);
    return NoContent();
}
```

**Correct (`[ApiController]` handles it automatically):**

```csharp
[ApiController] // automatically returns 422 ProblemDetails when ModelState is invalid
[Route("api/orders")]
public class OrdersController(IMediator mediator) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<Guid>> Create(
        [FromBody] CreateOrderCommand cmd, CancellationToken ct)
    {
        // No ModelState check needed — [ApiController] handles it
        return Ok(await mediator.Send(cmd, ct));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(
        [FromRoute] Guid id,
        [FromBody] UpdateOrderCommand cmd,
        CancellationToken ct)
    {
        // No ModelState check needed
        await mediator.Send(cmd with { OrderId = id }, ct);
        return NoContent();
    }
}
```

**Why it matters:**

Duplicated `ModelState.IsValid` checks across every action are noise that obscures business logic and are easy to forget, leading to endpoints that accept invalid data. `[ApiController]` centralizes this and automatically returns consistent `ValidationProblemDetails` (RFC 7807) on invalid input.

**Guidelines:**
- Always apply `[ApiController]` to controller classes — it also enables binding source inference and automatic 400 responses
- For Minimal APIs, use FluentValidation via MediatR pipeline behavior instead
- `[ApiController]` returns `ValidationProblemDetails` (HTTP 400) by default — override in `AddApiBehaviorOptions` if you need 422
- Don't mix `ModelState` validation and FluentValidation — pick one and apply it consistently
