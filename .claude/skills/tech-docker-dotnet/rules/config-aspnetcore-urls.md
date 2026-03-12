---
title: Configure Ports via ASPNETCORE_URLS Environment Variable
impact: HIGH
tags: [configuration, ports, aspnetcore, environment, docker]
---

## Configure Ports via ASPNETCORE_URLS Environment Variable

Set the listening port via the `ASPNETCORE_URLS` environment variable in the Dockerfile. Never hardcode the port inside `Program.cs`. Use port 8080 (unprivileged) when running as a non-root user.

**Incorrect (hardcoded port in code):**

```csharp
// Program.cs — hardcoded port
var app = builder.Build();
app.Run("http://localhost:5000"); // or app.Urls.Add("http://+:80")
// Requires rebuilding the image to change the port
// Port 80 requires root privileges — violates non-root container rule
```

```dockerfile
# Dockerfile hardcodes port in entrypoint
ENTRYPOINT ["dotnet", "OrderService.dll", "--urls", "http://+:80"]
# Port 80 = root required, and it's not overrideable without changing the image
```

**Correct (ASPNETCORE_URLS as default, overrideable at runtime):**

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish --chown=app:app /app/publish .
USER app

# Default port — overrideable with -e ASPNETCORE_URLS=http://+:9090 at docker run time
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=5s --start-period=15s --retries=3 \
    CMD curl -f http://localhost:8080/health/live || exit 1

ENTRYPOINT ["dotnet", "OrderService.dll"]
```

```csharp
// Program.cs — no port configuration needed
// ASP.NET Core reads ASPNETCORE_URLS automatically
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
// ... middleware registration
app.Run(); // uses ASPNETCORE_URLS from environment
```

**Runtime overrides per environment:**

```yaml
# docker-compose.yml — override per service
services:
  order-service:
    image: order-service:latest
    environment:
      - ASPNETCORE_URLS=http://+:8080
      - ASPNETCORE_ENVIRONMENT=Production
    ports:
      - "8080:8080"

# Kubernetes — override via pod spec
env:
  - name: ASPNETCORE_URLS
    value: "http://+:8080"
  - name: ASPNETCORE_ENVIRONMENT
    value: "Production"
```

**Why it matters:**

Hardcoded ports require rebuilding the Docker image to change. `ASPNETCORE_URLS` as an environment variable allows the same image to run on any port in any environment without modification. Port 8080 is an unprivileged port (> 1024), so the non-root `app` user can bind to it — port 80 requires root.

**Guidelines:**
- Use port 8080 as the default — it's conventional for containerized .NET services and works with non-root users
- Set `EXPOSE 8080` to document the port — it's metadata, not a firewall rule
- In Kubernetes, set `containerPort: 8080` in the pod spec and route via Service
- Use `ASPNETCORE_ENVIRONMENT=Production` in production — enables production-specific configuration and disables developer exception pages
- Never mix HTTP and HTTPS in containers — terminate TLS at the ingress/load balancer, not in the app container
