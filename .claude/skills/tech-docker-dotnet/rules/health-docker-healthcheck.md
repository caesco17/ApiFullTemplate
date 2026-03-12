---
title: Configure HEALTHCHECK in Dockerfile
impact: HIGH
tags: [health-check, dockerfile, kubernetes, readiness, docker]
---

## Configure HEALTHCHECK in Dockerfile

Add a `HEALTHCHECK` instruction targeting the `/health/live` endpoint. This enables Docker and Docker Compose to detect unhealthy containers and signals orchestrators that the container can serve traffic.

**Incorrect (no HEALTHCHECK):**

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish --chown=app:app /app/publish .
USER app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "OrderService.dll"]
# No HEALTHCHECK — Docker treats the container as healthy as long as the process runs
# A deadlocked service appears healthy to Docker Compose
```

**Correct (HEALTHCHECK targeting liveness endpoint):**

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish --chown=app:app /app/publish .
USER app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

# Health check — polls /health/live every 30s
# start-period allows the app time to start before checks begin
HEALTHCHECK \
    --interval=30s \
    --timeout=5s \
    --start-period=15s \
    --retries=3 \
    CMD curl -f http://localhost:8080/health/live || exit 1

ENTRYPOINT ["dotnet", "OrderService.dll"]
```

**For .NET with curl not available (alternative using wget):**

```dockerfile
HEALTHCHECK \
    --interval=30s \
    --timeout=5s \
    --start-period=15s \
    --retries=3 \
    CMD wget -qO- http://localhost:8080/health/live || exit 1
```

**ASP.NET Core health endpoint setup (required):**

```csharp
// Program.cs — register health checks
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("database");

var app = builder.Build();

// Liveness — process alive, no external deps
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false })
   .AllowAnonymous();

// Readiness — all external deps healthy
app.MapHealthChecks("/health/ready")
   .AllowAnonymous();
```

**Why it matters:**

Without `HEALTHCHECK`, Docker considers the container healthy as long as the process is running — even if the application is deadlocked, OOM-killed (and restarted), or caught in an infinite retry loop. Docker Compose uses `HEALTHCHECK` to determine when dependent services can start (`depends_on: condition: service_healthy`).

**Guidelines:**
- Target `/health/live` (not `/health/ready`) for the Docker HEALTHCHECK — liveness checks process health only
- Use `--start-period` to avoid false-positive failures during startup (database migrations, warm-up)
- Kubernetes has separate liveness/readiness/startup probes — the Docker HEALTHCHECK complements these for local Docker environments
- The `curl` or `wget` commands must be available in the base image — `dotnet/aspnet:8.0` includes both
- Set `--timeout` shorter than `--interval` to avoid overlapping health checks
