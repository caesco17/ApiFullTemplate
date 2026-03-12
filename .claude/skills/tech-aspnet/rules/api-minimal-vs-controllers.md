---
title: Choose Minimal APIs vs Controllers Appropriately
impact: HIGH
tags: [minimal-api, controllers, routing, aspnetcore, architecture]
---

## Choose Minimal APIs vs Controllers Appropriately

Use Minimal APIs for focused services with few endpoints. Use Controllers when you need action filters, complex attribute routing, or shared behavior across many endpoints via base classes. Both can coexist in the same project.

**Incorrect (wrong approach for context):**

```csharp
// Minimal APIs for a 50-endpoint API with duplicated cross-cutting concerns
app.MapPost("/orders", async (CreateOrderDto dto, IOrderService svc, CancellationToken ct) => { ... });
app.MapGet("/orders/{id}", async (Guid id, IOrderService svc, CancellationToken ct) => { ... });
app.MapPut("/orders/{id}", async (Guid id, UpdateOrderDto dto, IOrderService svc, CancellationToken ct) => { ... });
// ... 47 more endpoints, all duplicating auth/logging/error handling

// Also wrong: heavyweight controller for a 2-endpoint microservice
[ApiController]
[Route("api/[controller]")]
public class PingController : ApiControllerBase // empty base class with nothing shared
{
    [HttpGet] public IActionResult Ping() => Ok("pong");
}
```

**Correct (right tool for the scope):**

```csharp
// Minimal APIs: focused microservice or small feature module
var ordersGroup = app.MapGroup("/api/orders")
    .RequireAuthorization()
    .WithTags("Orders");

ordersGroup.MapPost("/", PlaceOrder);
ordersGroup.MapGet("/{id:guid}", GetOrderById);
ordersGroup.MapPut("/{id:guid}/cancel", CancelOrder);

// Controllers: large domain with shared base class behavior
[ApiController]
[Route("api/[controller]")]
public abstract class TenantApiController : ControllerBase
{
    protected Guid TenantId => Guid.Parse(User.FindFirstValue("tenant_id")!);
}

[Route("api/orders")]
public class OrdersController(IMediator mediator) : TenantApiController
{
    [HttpPost]
    public async Task<ActionResult<Guid>> Place([FromBody] PlaceOrderCommand cmd, CancellationToken ct)
        => Ok(await mediator.Send(cmd with { TenantId = TenantId }, ct));
}
```

**Why it matters:**

Minimal APIs for large APIs without organization create duplicated auth, logging, and validation code on every endpoint. Controllers for simple microservices add boilerplate with no shared value. Using the wrong approach multiplies maintenance burden.

**Guidelines:**
- 1–15 endpoints → Minimal APIs with `MapGroup` for organization
- 15+ endpoints with shared behavior → Controllers with a shared base class
- Use `MapGroup` to apply auth, rate limiting, and tags to endpoint families
- Both can use MediatR — Minimal APIs inject `IMediator` as a parameter
- Prefer Minimal APIs for new services in .NET 8+ unless you have a specific reason for controllers
