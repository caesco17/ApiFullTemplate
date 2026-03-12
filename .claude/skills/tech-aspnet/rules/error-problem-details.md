---
title: Return ProblemDetails for All Error Responses
impact: HIGH
tags: [problem-details, error-handling, rfc7807, http, aspnetcore]
---

## Return ProblemDetails for All Error Responses

All error responses must use RFC 7807 `ProblemDetails` format. Register `AddProblemDetails()` and configure a global exception handler that maps exceptions to `ProblemDetails`. Never return raw error strings, custom error shapes, or bare status codes.

**Incorrect (inconsistent error formats):**

```csharp
// Controller A returns one shape
return BadRequest("Invalid customer ID");

// Controller B returns another shape
return StatusCode(404, new { error = "Order not found", code = "ORDER_404" });

// Controller C throws unhandled — returns 500 with stack trace
throw new InvalidOperationException("Database connection failed");
```

**Correct (consistent ProblemDetails via global handler):**

```csharp
// Program.cs
builder.Services.AddProblemDetails();

var app = builder.Build();
app.UseExceptionHandler(); // uses ProblemDetails automatically in .NET 8+

// Or custom mapping for known exception types:
app.UseExceptionHandler(exApp => exApp.Run(async ctx =>
{
    var ex = ctx.Features.Get<IExceptionHandlerFeature>()?.Error;
    var pd = ex switch
    {
        NotFoundException nfe => new ProblemDetails
        {
            Status = 404, Title = "Not Found", Detail = nfe.Message,
            Type = "https://errors.myapp.com/not-found"
        },
        ValidationException ve => new ValidationProblemDetails(ve.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()))
        {
            Status = 422
        },
        _ => new ProblemDetails { Status = 500, Title = "Internal Server Error" }
    };
    ctx.Response.StatusCode = pd.Status ?? 500;
    await ctx.Response.WriteAsJsonAsync(pd);
}));

// Minimal API — TypedResults.Problem
app.MapGet("/orders/{id}", async (Guid id, IOrderService svc, CancellationToken ct) =>
{
    var order = await svc.GetByIdAsync(id, ct);
    return order is null
        ? TypedResults.Problem(title: "Order not found", statusCode: 404)
        : TypedResults.Ok(order);
});
```

**Why it matters:**

Without a standard error format, every client must parse different error shapes per endpoint. `ProblemDetails` is machine-readable, extensible with custom fields (`extensions`), and supported natively by ASP.NET Core tooling. It's also the format expected by OpenAPI/Swagger documentation.

**Guidelines:**
- Register `AddProblemDetails()` in every ASP.NET Core service
- Map domain exceptions (NotFoundException, ValidationException) to specific status codes in one place
- Never include stack traces or internal details in ProblemDetails in production
- Use `type` URLs that point to documentation for the error category
- Add request IDs (`traceId`) to ProblemDetails extensions for support correlation
