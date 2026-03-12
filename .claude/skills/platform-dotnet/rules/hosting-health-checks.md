---
title: Register Health Checks for Every External Dependency
impact: MEDIUM
tags: [health-checks, hosting, kubernetes, readiness, dotnet]
---

## Register Health Checks for Every External Dependency

Register `AddHealthChecks()` with checks for every external dependency: database, cache, message broker, and critical external APIs. Expose separate `/health/live` (liveness — is the process running?) and `/health/ready` (readiness — can it serve traffic?) endpoints.

**Incorrect (no health checks):**

```csharp
// Program.cs — no health checks registered
var app = builder.Build();
app.MapControllers();
app.Run();

// Kubernetes has no signal when the database is unreachable
// Pod stays in rotation and serves 500s to all clients
```

**Correct (health checks for all external dependencies):**

```csharp
// Program.cs
builder.Services
    .AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("database")           // EF Core ping
    .AddStackExchangeRedisCheck("redis", options.Value.RedisConnectionString)
    .AddCheck<ServiceBusHealthCheck>("servicebus")         // custom check
    .AddUrlGroup(new Uri("https://api.payment.com/health"), "payment-gateway");

var app = builder.Build();

// Liveness: is the process alive? (no external deps)
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false // only process-level checks
});

// Readiness: can the service serve traffic? (all deps)
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

app.MapControllers();
app.Run();
```

**Why it matters:**

Without health checks, Kubernetes cannot detect when a pod's database connection is lost — it continues routing traffic to the pod, and clients receive 500 errors. Separate liveness and readiness probes prevent premature pod restarts during slow startup (liveness) while still preventing traffic to an unready pod (readiness).

**Guidelines:**
- Liveness (`/health/live`): only check that the process is functional — no external dependency checks
- Readiness (`/health/ready`): check all external dependencies the service needs to serve requests
- Register `[AllowAnonymous]` on health endpoints — they must be reachable without authentication from within the cluster
- Add startup probes in Kubernetes for services with slow initialization (database migrations, warm-up)
- Use `AspNetCore.HealthChecks.*` NuGet packages for common checks (Redis, SQL Server, RabbitMQ, etc.)
