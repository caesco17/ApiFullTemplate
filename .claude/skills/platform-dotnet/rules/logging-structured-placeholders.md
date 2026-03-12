---
title: Use Named Placeholders in Log Calls
impact: HIGH
tags: [logging, structured-logging, ilogger, serilog, dotnet]
---

## Use Named Placeholders in Log Calls

Always use named placeholders `{PropertyName}` in log message templates. Never use string interpolation (`$"..."`) or `string.Format` in log calls. Named placeholders are captured as structured properties, enabling log querying by field in tools like Seq, Datadog, Application Insights, and Grafana Loki.

**Incorrect (string interpolation destroys structure):**

```csharp
public async Task PlaceOrderAsync(Guid customerId, CancellationToken ct)
{
    // Interpolation: eager evaluation even if log level is disabled
    // Result is a flat string — cannot query by orderId or customerId
    _logger.LogInformation($"Placing order for customer {customerId} at {DateTime.UtcNow}");

    var order = await _repo.CreateAsync(customerId, ct);

    _logger.LogInformation($"Order {order.Id} placed successfully for {customerId}");
}
```

**Correct (named placeholders, structured properties):**

```csharp
public async Task PlaceOrderAsync(Guid customerId, CancellationToken ct)
{
    // Template evaluated lazily only if log level is enabled
    // CustomerId and Timestamp captured as queryable properties
    _logger.LogInformation("Placing order for customer {CustomerId}", customerId);

    var order = await _repo.CreateAsync(customerId, ct);

    _logger.LogInformation("Order placed successfully {OrderId} {CustomerId}",
        order.Id, customerId);
}
```

**Why it matters:**

String interpolation eagerly evaluates the string and boxes all value types, even when the log level is disabled — this is wasted CPU and allocation on every hot-path log call. Named placeholders are captured as structured key-value pairs, enabling `SELECT * FROM logs WHERE OrderId = '...'` style queries in log aggregation tools. A flat interpolated string cannot be queried by field.

**Guidelines:**
- Use `PascalCase` for placeholder names: `{OrderId}`, `{CustomerId}`, `{ItemCount}`
- Place the most discriminating properties first in the template for readability in log viewers
- Never log sensitive data (passwords, tokens, PII) as structured properties — they appear in plain text in log backends
- Use `LoggerMessage.Define` or `[LoggerMessage]` source generators for high-frequency log calls (eliminates boxing and allocation entirely)
- Log at the right level: `Debug` for diagnostic detail, `Information` for business events, `Warning` for recoverable issues, `Error` for failures
