---
title: Use Named Meter Instances for Domain Metrics
impact: HIGH
tags: [metrics, meter, counter, histogram, otel, dotnet]
---

## Use Named Meter Instances for Domain Metrics

Create a single `Meter` per service. Define domain-meaningful instruments: `Counter<long>` for events (orders placed, errors, retries), `Histogram<double>` for distributions (request duration, payload size, queue depth).

**Incorrect (no metrics, or generic/unnamed):**

```csharp
// No custom metrics — observability blind spot for business events
public async Task<Guid> Handle(PlaceOrderCommand cmd, CancellationToken ct)
{
    var order = Order.Place(cmd.CustomerId, cmd.Items);
    await _repo.AddAsync(order, ct);
    await _uow.SaveChangesAsync(ct);
    return order.Id.Value;
    // No signal that an order was placed — cannot alert on order rate drops
}
```

**Correct (domain metrics with named meter):**

```csharp
// Centralized metrics definitions
public static class OrderMetrics
{
    private static readonly Meter Meter = new("OrderService.Orders", "1.0.0");

    public static readonly Counter<long> OrdersPlaced =
        Meter.CreateCounter<long>(
            "orders.placed",
            unit: "{orders}",
            description: "Total number of orders placed");

    public static readonly Counter<long> OrdersFailed =
        Meter.CreateCounter<long>(
            "orders.failed",
            unit: "{orders}",
            description: "Total number of order placement failures");

    public static readonly Histogram<double> OrderValue =
        Meter.CreateHistogram<double>(
            "orders.value",
            unit: "USD",
            description: "Distribution of order values in USD");

    public static readonly Histogram<double> CheckoutDuration =
        Meter.CreateHistogram<double>(
            "orders.checkout_duration",
            unit: "ms",
            description: "Time taken to complete order placement");
}

// Usage in handler
public async Task<Guid> Handle(PlaceOrderCommand cmd, CancellationToken ct)
{
    var sw = Stopwatch.StartNew();
    try
    {
        var order = Order.Place(cmd.CustomerId, cmd.Items);
        await _repo.AddAsync(order, ct);
        await _uow.SaveChangesAsync(ct);

        OrderMetrics.OrdersPlaced.Add(1,
            new TagList { { "channel", cmd.Channel }, { "currency", "USD" } });
        OrderMetrics.OrderValue.Record(order.Total.Amount);
        return order.Id.Value;
    }
    catch (Exception)
    {
        OrderMetrics.OrdersFailed.Add(1, new TagList { { "channel", cmd.Channel } });
        throw;
    }
    finally
    {
        OrderMetrics.CheckoutDuration.Record(sw.Elapsed.TotalMilliseconds);
    }
}
```

**Why it matters:**

Without custom domain metrics, you can only observe infrastructure health (CPU, memory, request rate). Domain metrics expose business health: "order placement rate dropped 80%" is far more actionable than "CPU is fine". Counters and histograms integrate automatically with Prometheus, Grafana dashboards, and Azure Monitor alerts.

**Guidelines:**
- Use `Counter<long>` for monotonically increasing events (orders, errors, retries, payments)
- Use `Histogram<double>` for distributions (duration, size, value) — enables P50/P95/P99 percentile alerts
- Add high-cardinality dimensions as `TagList` entries: `channel`, `status`, `tier` — never `user_id` or `order_id`
- Register the meter name in `AddMeter(...)` during OpenTelemetry setup
- Define metrics as static fields — meters and instruments are expensive to create
