---
title: Run Container as Non-Root User
impact: CRITICAL
tags: [security, docker, non-root, least-privilege, kubernetes]
---

## Run Container as Non-Root User

In the final Dockerfile stage, switch to a non-root user before `ENTRYPOINT`. The `mcr.microsoft.com/dotnet/aspnet` base image includes the `app` user (UID 1000) and `app` group — use them.

**Incorrect (running as root):**

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
# No USER instruction — container runs as root (UID 0)
ENTRYPOINT ["dotnet", "OrderService.dll"]
```

**Correct (non-root user):**

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# The 'app' user (UID 1000) is pre-created in the aspnet base image
# Ensure published files are owned by the non-root user
COPY --from=publish --chown=app:app /app/publish .

# Switch to non-root before runtime
USER app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "OrderService.dll"]
```

**For custom non-root user (if not using dotnet/aspnet base):**

```dockerfile
FROM mcr.microsoft.com/dotnet/runtime:8.0 AS final
WORKDIR /app

# Create non-root user
RUN addgroup --system --gid 1001 appgroup && \
    adduser --system --uid 1001 --ingroup appgroup --no-create-home appuser

COPY --from=publish --chown=appuser:appgroup /app/publish .
USER appuser

ENTRYPOINT ["dotnet", "MyWorker.dll"]
```

**Why it matters:**

Containers running as root (UID 0) inherit superuser privileges within the container. In the event of a container escape vulnerability (kernel exploit), a root container process can gain root access on the host. Container security scanners (Trivy, Snyk) flag root containers as CRITICAL findings. Kubernetes Pod Security Standards (`restricted` policy) reject root containers by default.

**Guidelines:**
- Always use `USER app` in the final stage — the `dotnet/aspnet` image pre-creates this user
- Use `--chown=app:app` on `COPY --from=publish` to ensure the app files are readable by the non-root user
- Use port 8080 (or any port > 1024) — ports below 1024 require root privileges to bind
- In Kubernetes, set `runAsNonRoot: true` and `runAsUser: 1000` in the pod `securityContext` as defense-in-depth
- If your app writes to the filesystem at runtime, ensure directories are writable by the `app` user during build
