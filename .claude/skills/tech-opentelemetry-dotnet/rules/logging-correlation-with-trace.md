---
title: Correlate Log Entries With Trace IDs
impact: HIGH
tags: [logging, tracing, correlation, structured-logging, otel, dotnet]
---

## Correlate Log Entries With Trace IDs

Configure the OpenTelemetry logging bridge so that `TraceId` and `SpanId` are automatically injected into every log entry when a trace is active. This enables navigating from a log entry directly to its distributed trace in Grafana, Datadog, or Application Insights.

**Incorrect (logs and traces disconnected):**

```csharp
// No OpenTelemetry logging bridge configured
// Logs have no trace context — impossible to correlate with traces
builder.Logging.AddConsole();
// ... no AddOpenTelemetry() on logging
```

**Correct (OpenTelemetry logging bridge injects trace context):**

```csharp
// Program.cs
builder.Logging.AddOpenTelemetry(logging =>
{
    logging.IncludeScopes = true;
    logging.IncludeFormattedMessage = true;
    // Adds TraceId and SpanId to every log record when a trace is active
});

builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddSource(Telemetry.Source.Name)
        .AddOtlpExporter(opt => opt.Endpoint = new Uri(otlpEndpoint)))
    .WithLogging(logging => logging
        .AddOtlpExporter()); // ship logs to same OTLP backend

// Log output automatically includes TraceId/SpanId when in a trace context:
// {
//   "message": "Order placed successfully",
//   "OrderId": "abc-123",
//   "TraceId": "4bf92f3577b34da6a3ce929d0e0e4736",  ← injected automatically
//   "SpanId": "00f067aa0ba902b7",                     ← injected automatically
//   "Timestamp": "2024-01-15T10:30:00Z"
// }
public async Task<Guid> Handle(PlaceOrderCommand cmd, CancellationToken ct)
{
    using var activity = Telemetry.Source.StartActivity("PlaceOrder");

    var order = Order.Place(cmd.CustomerId, cmd.Items);
    await _repo.AddAsync(order, ct);
    await _uow.SaveChangesAsync(ct);

    // TraceId and SpanId are automatically included in this log entry
    _logger.LogInformation("Order placed successfully {OrderId}", order.Id);
    return order.Id.Value;
}
```

**Why it matters:**

Without log-trace correlation, investigating a production incident requires manually matching timestamps between log lines and distributed trace spans — a slow, error-prone process. With correlation, clicking a log entry in Grafana Loki or Datadog shows the full distributed trace for that exact request, spanning all services involved.

**Guidelines:**
- Use `AddOtlpExporter()` on the logging builder to ship structured logs to the same OTLP backend as traces
- Set `IncludeScopes = true` to capture `ILogger.BeginScope(...)` scopes (e.g., request ID, user ID)
- For Serilog, use `Serilog.Enrichers.Span` package to enrich log events with trace context
- For Application Insights, use `builder.Services.AddApplicationInsightsTelemetry()` — it correlates automatically
- Configure the same `service.name` resource attribute in tracing and logging — backends use it to link them
