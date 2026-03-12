---
title: Use IOptions for Strongly-Typed Configuration
impact: HIGH
tags: [configuration, ioptions, settings, dotnet]
---

## Use IOptions for Strongly-Typed Configuration

Bind configuration sections to typed classes using `services.Configure<TSettings>(config.GetSection("SectionName"))`. Inject `IOptions<TSettings>` (singleton), `IOptionsSnapshot<TSettings>` (scoped, reloads per request), or `IOptionsMonitor<TSettings>` (reacts to changes). Never inject raw `IConfiguration` into business logic or services.

**Incorrect (raw IConfiguration in service):**

```csharp
public class PaymentService(IConfiguration configuration)
{
    public async Task ProcessAsync(Payment payment, CancellationToken ct)
    {
        // Magic string key — typo fails silently at runtime
        var apiKey = configuration["PaymentGateway:ApiKey"];
        var baseUrl = configuration["PaymentGateway:BaseUrl"]; // null if missing

        var client = new HttpClient { BaseAddress = new Uri(baseUrl!) };
        // ...
    }
}
```

**Correct (strongly-typed IOptions):**

```csharp
// Settings class
public class PaymentGatewaySettings
{
    public const string SectionName = "PaymentGateway";

    [Required]
    public string ApiKey { get; init; } = string.Empty;

    [Required, Url]
    public string BaseUrl { get; init; } = string.Empty;

    public int TimeoutSeconds { get; init; } = 30;
}

// Registration in Program.cs
builder.Services
    .AddOptions<PaymentGatewaySettings>()
    .BindConfiguration(PaymentGatewaySettings.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart(); // fail fast at startup if config is missing

// Service using typed options
public class PaymentService(IOptions<PaymentGatewaySettings> options)
{
    private readonly PaymentGatewaySettings _settings = options.Value;

    public async Task ProcessAsync(Payment payment, CancellationToken ct)
    {
        var client = new HttpClient { BaseAddress = new Uri(_settings.BaseUrl) };
        // ...
    }
}
```

**Why it matters:**

Raw `IConfiguration` strings fail silently — a mistyped key returns `null` and causes a `NullReferenceException` deep in a code path, not at startup. Strongly-typed options with `ValidateOnStart()` catch missing or malformed config immediately when the application starts, before any requests are served.

**Guidelines:**
- Use `ValidateDataAnnotations()` + `ValidateOnStart()` on all critical settings
- Use `IOptions<T>` for settings that don't change; `IOptionsSnapshot<T>` for per-request reloads
- Define `public const string SectionName` on the settings class to avoid magic strings at registration
- Keep settings classes flat — one class per config section, no deep nesting
- In tests, use `Options.Create(new TSettings { ... })` to inject settings without a real config file
