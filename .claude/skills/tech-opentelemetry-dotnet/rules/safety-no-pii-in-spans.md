---
title: Never Include PII or Secrets in Span Attributes or Logs
impact: CRITICAL
tags: [security, pii, compliance, tracing, gdpr, otel]
---

## Never Include PII or Secrets in Span Attributes or Logs

Span attributes, span events, and trace logs must never contain PII (names, emails, phone numbers, payment card details) or secrets (API keys, tokens, passwords). Use opaque IDs (GUIDs) to identify entities in traces.

**Incorrect (PII and secrets in spans):**

```csharp
public async Task<Order> PlaceOrderAsync(PlaceOrderCommand cmd, CancellationToken ct)
{
    using var activity = Telemetry.Source.StartActivity("PlaceOrder");

    // PII — never log personal data in spans
    activity?.SetTag("customer.email", cmd.CustomerEmail);
    activity?.SetTag("customer.phone", cmd.CustomerPhone);
    activity?.SetTag("payment.card_number", cmd.CardNumber);  // Critical security violation

    // Secrets — never log tokens or keys
    activity?.SetTag("auth.token", _httpContext.Request.Headers.Authorization.ToString());
    activity?.SetTag("api.key", _settings.ApiKey);

    // ...
}
```

**Correct (opaque IDs and non-sensitive metadata only):**

```csharp
public async Task<Order> PlaceOrderAsync(PlaceOrderCommand cmd, CancellationToken ct)
{
    using var activity = Telemetry.Source.StartActivity("PlaceOrder");

    // Safe: opaque IDs only
    activity?.SetTag("order.customer_id", cmd.CustomerId.ToString());
    activity?.SetTag("order.item_count", cmd.Items.Count);
    activity?.SetTag("order.total_amount", cmd.EstimatedTotal);  // amount is OK, no card data

    try
    {
        var order = await _orderService.PlaceAsync(cmd, ct);
        activity?.SetTag("order.id", order.Id.ToString());
        activity?.SetStatus(ActivityStatusCode.Ok);
        return order;
    }
    catch (Exception ex)
    {
        // Record exception without sensitive details
        activity?.RecordException(ex);
        activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
        throw;
    }
}
```

**Why it matters:**

Telemetry data flows to multiple backends (Datadog, Jaeger, Grafana, Azure Monitor) that often have broader access control than production databases. A developer on a junior team may have access to Datadog traces but not the production database. PII in traces creates GDPR/CCPA violations, security incidents, and potential data breaches through a less-controlled channel.

**Guidelines:**
- Never tag spans with: emails, names, phone numbers, addresses, IP addresses, payment card data, SSNs
- Never tag spans with: API keys, JWT tokens, passwords, connection strings, signing keys
- Use GUIDs/IDs to identify users, orders, customers — correlate with PII in secure storage if needed for support
- Before shipping spans to a vendor, audit all `SetTag` calls in a code review
- Use OpenTelemetry's `Redaction` processor or attribute filtering to scrub known PII fields at the SDK level
