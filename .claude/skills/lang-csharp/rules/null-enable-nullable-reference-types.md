---
title: Enable Nullable Reference Types
impact: CRITICAL
tags: [nullable, null-safety, compiler, csharp]
---

## Enable Nullable Reference Types

Enable nullable reference types in every project by setting `<Nullable>enable</Nullable>` in the `.csproj`. Use `string?` for values that can be null and `string` for values that are guaranteed non-null. Handle null explicitly at boundaries using null checks or null-coalescing operators.

**Incorrect (NRTs disabled, silent nulls):**

```csharp
// .csproj missing <Nullable>enable</Nullable>
public class OrderService
{
    public Order GetOrder(string id)
    {
        var order = _repo.Find(id); // could return null — no warning
        return order.Total > 0 ? order : null; // silent null return
    }
}
```

**Correct (NRTs enabled, intent explicit):**

```xml
<!-- OrderService.csproj -->
<PropertyGroup>
  <Nullable>enable</Nullable>
</PropertyGroup>
```

```csharp
public class OrderService
{
    public Order? GetOrder(string id) // nullable return is explicit
    {
        var order = _repo.Find(id);
        return order?.Total > 0 ? order : null;
    }

    public async Task ProcessAsync(string id, CancellationToken ct)
    {
        var order = GetOrder(id) ?? throw new NotFoundException(id); // guard at use site
        await _processor.ProcessAsync(order, ct);
    }
}
```

**Why it matters:**

Nullable reference types surface potential `NullReferenceException` bugs at compile time rather than at runtime in production. They make API contracts explicit: callers know whether to expect null without reading documentation. The compiler warning is a free code review that scales.

**Guidelines:**
- Set `<Nullable>enable</Nullable>` in every `.csproj`, including test projects
- Annotate method return types with `?` when null is a valid return value
- Use `is null` / `is not null` for null checks (not `== null`) — works with overloaded equality operators
- Use `??` and `?.` for concise null propagation
- Guard against null at the entry point of a method, not deep inside logic
