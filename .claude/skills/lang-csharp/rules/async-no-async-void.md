---
title: Never Use async void
impact: CRITICAL
tags: [async, exceptions, events, dotnet]
---

## Never Use async void

`async void` methods cannot be awaited, cannot have exceptions caught by callers, and their completion is unobservable. The only valid exception is event handlers (which have `void` return type by convention). All other async methods must return `Task` or `Task<T>`.

**Incorrect (async void swallows exceptions):**

```csharp
public class OrderProcessor
{
    // Cannot be awaited — caller gets no result or exception
    public async void ProcessOrderAsync(Guid orderId)
    {
        var order = await _repo.GetAsync(orderId);
        await _emailService.SendConfirmationAsync(order); // exception here crashes the process
    }
}

// Called without await — fire and forget with no error handling
_processor.ProcessOrderAsync(orderId);
```

**Correct (Task return — exceptions propagate):**

```csharp
public class OrderProcessor
{
    public async Task ProcessOrderAsync(Guid orderId, CancellationToken ct)
    {
        var order = await _repo.GetAsync(orderId, ct);
        await _emailService.SendConfirmationAsync(order, ct);
    }
}

// Caller can await and handle exceptions
await _processor.ProcessOrderAsync(orderId, ct);

// Acceptable: event handler (framework constraint)
private async void OnOrderReceived(object sender, OrderReceivedEventArgs e)
{
    try
    {
        await _processor.ProcessOrderAsync(e.OrderId, CancellationToken.None);
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Failed to process order {OrderId}", e.OrderId);
    }
}
```

**Why it matters:**

Unhandled exceptions in `async void` methods are not caught by the caller's `try/catch` and crash the process in .NET applications (they're raised on the `ThreadPool`). They're untestable because you cannot `await` them. Their execution is invisible — the caller has no way to know when they complete or if they failed.

**Guidelines:**
- Return `Task` from every async method except event handlers
- If you need fire-and-forget, use `Task.Run(...)` and log exceptions explicitly
- When wrapping event handlers that must be async, always include a `try/catch` inside the handler body
- Mark `async void` usages as compiler warnings with an analyzer (e.g., Roslynator `RCS1229`)
