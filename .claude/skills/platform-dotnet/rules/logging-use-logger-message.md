---
title: Use LoggerMessage Source Generators for High-Frequency Logs
impact: MEDIUM
tags: [logging, performance, source-generator, ilogger, dotnet]
---

## Use LoggerMessage Source Generators for High-Frequency Logs

For log calls on hot paths (request processing, inner loops, per-entity operations), use `[LoggerMessage]` source-generated partial methods instead of calling `_logger.LogInformation(...)` directly. Source-generated methods eliminate boxing, allocation, and string formatting when the log level is disabled.

**Incorrect (direct logger calls on hot path):**

```csharp
public class OrderProcessor(ILogger<OrderProcessor> logger)
{
    public async Task ProcessBatchAsync(IReadOnlyList<Order> orders, CancellationToken ct)
    {
        foreach (var order in orders)
        {
            // Allocates string on every call, boxes Guid, even when Debug is disabled
            logger.LogDebug("Processing order {OrderId} with {ItemCount} items",
                order.Id, order.Items.Count);

            await ProcessAsync(order, ct);
        }
    }
}
```

**Correct (source-generated LoggerMessage):**

```csharp
public partial class OrderProcessor(ILogger<OrderProcessor> logger)
{
    public async Task ProcessBatchAsync(IReadOnlyList<Order> orders, CancellationToken ct)
    {
        foreach (var order in orders)
        {
            LogProcessingOrder(logger, order.Id, order.Items.Count); // zero allocation
            await ProcessAsync(order, ct);
        }
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Processing order {OrderId} with {ItemCount} items")]
    private static partial void LogProcessingOrder(ILogger logger, Guid orderId, int itemCount);
}
```

**Why it matters:**

The `[LoggerMessage]` source generator produces a static method that checks the log level before doing any work. When `Debug` is disabled in production, the call is a single branch check — no string formatting, no boxing, no allocation. For services processing thousands of items per second, this eliminates significant GC pressure.

**Guidelines:**
- Use `[LoggerMessage]` for any log call inside a loop or on a per-request hot path
- Define partial log methods as `private static partial void` — the source generator fills in the implementation
- For one-off log calls (startup, error paths), regular `_logger.LogError(...)` calls are fine
- Group all `[LoggerMessage]` definitions at the bottom of the class for discoverability
- The source generator enforces correct log level, template, and parameter types at compile time
