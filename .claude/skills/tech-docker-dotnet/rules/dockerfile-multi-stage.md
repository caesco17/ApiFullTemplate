---
title: Use Multi-Stage Dockerfiles for .NET
impact: HIGH
tags: [dockerfile, multi-stage, build, runtime, size, dotnet]
---

## Use Multi-Stage Dockerfiles for .NET

Use three stages: `build` (restore + build), `publish` (dotnet publish), `final` (runtime-only base image). The final stage uses `mcr.microsoft.com/dotnet/aspnet` — the runtime-only image (~200MB) not the SDK (~700MB).

**Incorrect (single-stage with full SDK):**

```dockerfile
# Single stage — ships SDK, build tools, NuGet cache to production
FROM mcr.microsoft.com/dotnet/sdk:8.0
WORKDIR /app
COPY . .
RUN dotnet publish -c Release -o /app/publish
ENTRYPOINT ["dotnet", "/app/publish/OrderService.dll"]
# Image size: ~700MB — includes compiler, SDK tools, intermediate build artifacts
```

**Correct (multi-stage — minimal runtime image):**

```dockerfile
# Stage 1: Restore dependencies (layer cached unless .csproj changes)
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy only project files first for layer caching
COPY ["src/OrderService/OrderService.csproj", "src/OrderService/"]
COPY ["src/OrderService.Domain/OrderService.Domain.csproj", "src/OrderService.Domain/"]
COPY ["src/OrderService.Infrastructure/OrderService.Infrastructure.csproj", "src/OrderService.Infrastructure/"]
RUN dotnet restore "src/OrderService/OrderService.csproj"

# Copy all source and build
COPY . .
RUN dotnet build "src/OrderService/OrderService.csproj" -c Release --no-restore -o /app/build

# Stage 2: Publish
FROM build AS publish
RUN dotnet publish "src/OrderService/OrderService.csproj" \
    -c Release \
    --no-build \
    -o /app/publish \
    /p:UseAppHost=false

# Stage 3: Final runtime image — no SDK, no build tools
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Security: non-root user (see security-non-root-user rule)
USER app

COPY --from=publish --chown=app:app /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=5s --start-period=15s --retries=3 \
    CMD curl -f http://localhost:8080/health/live || exit 1

ENTRYPOINT ["dotnet", "OrderService.dll"]
```

**Why it matters:**

Single-stage images using `dotnet/sdk` ship the entire .NET SDK (~700MB), all build tools, NuGet cache, and intermediate build artifacts to production. The runtime-only `dotnet/aspnet` image is ~200MB and contains only what's needed to run the application. A smaller attack surface means fewer vulnerabilities and faster container registry pulls.

**Guidelines:**
- Copy `.csproj` files before source code — Docker caches the restore layer until project files change
- Use `--no-restore` and `--no-build` flags in subsequent stages to avoid redundant operations
- Use `/p:UseAppHost=false` to skip generating a native executable wrapper — the `dotnet` command handles startup
- Use `--chown=app:app` on `COPY --from=publish` to ensure files are owned by the non-root user
- Pin image tags to specific patch versions in production: `dotnet/aspnet:8.0.10` not `dotnet/aspnet:8.0`
