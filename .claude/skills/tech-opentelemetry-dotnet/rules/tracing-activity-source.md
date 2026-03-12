---
title: Use ActivitySource for Custom Spans
impact: HIGH
tags: [tracing, activitysource, spans, otel, dotnet]
---

## Use ActivitySource for Custom Spans

Define a static `ActivitySource` per service or component. Use `_activitySource.StartActivity("OperationName")` to create custom spans. Register the source name in `AddSource(...)` during OpenTelemetry setup — unregistered sources are silently dropped.

**Incorrect (unregistered source or raw Activity):**

```csharp
// Creating Activity without ActivitySource — not captured by OpenTelemetry
var activity = new Activity("PlaceOrder").Start();

// ActivitySource not registered in OpenTelemetry builder — spans are silently dropped
using var activity = new ActivitySource("MyService").StartActivity("ProcessOrder");
```

**Correct (registered ActivitySource with semantic tags):**

```csharp
// Shared telemetry definitions — defined once per service
public static class Telemetry
{
    public static readonly ActivitySource Source =
        new("OrderService", "1.0.0"); // name must match AddSource registration

    public static readonly Meter Meter =
        new("OrderService", "1.0.0");
}

// Registration in Program.cs
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddEntityFrameworkCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddSource(Telemetry.Source.Name) // register your custom source
        .AddOtlpExporter())
    .WithMetrics(metrics => metrics
        .AddMeter(Telemetry.Meter.Name)
        .AddOtlpExporter());

// Usage in handler
public async Task<Guid> Handle(PlaceOrderCommand cmd, CancellationToken ct)
{
    using var activity = Telemetry.Source.StartActivity("PlaceOrder");
    activity?.SetTag("order.customer_id", cmd.CustomerId.ToString());
    activity?.SetTag("order.item_count", cmd.Items.Count);

    try
    {
        var order = Order.Place(cmd.CustomerId, cmd.Items);
        await _repo.AddAsync(order, ct);
        await _uow.SaveChangesAsync(ct);

        activity?.SetTag("order.id", order.Id.ToString());
        activity?.SetStatus(ActivityStatusCode.Ok);
        return order.Id.Value;
    }
    catch (Exception ex)
    {
        activity?.RecordException(ex);
        activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
        throw;
    }
}
```

**Why it matters:**

Spans created outside registered `ActivitySource` instances are silently dropped by the OpenTelemetry SDK — they never reach the backend. The `StartActivity` call also returns `null` when sampling decides not to record the span, so `?.` null-conditional access is required on every tag operation.

**Guidelines:**
- Always use `?.SetTag(...)` — `StartActivity` returns `null` when the span is not sampled
- Use `activity?.RecordException(ex)` in catch blocks instead of manually creating error events
- Define one `ActivitySource` per service (or one per major domain area for large services)
- The `ActivitySource` name must exactly match the string passed to `AddSource(...)` at registration
- Use `using var` to ensure the span is ended (disposed) when the method exits
