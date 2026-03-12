# ── Build stage ────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project files first for layer caching
COPY ["src/Api/ApiFullTemplate.Api.csproj", "src/Api/"]
COPY ["src/Application/ApiFullTemplate.Application.csproj", "src/Application/"]
COPY ["src/Domain/ApiFullTemplate.Domain.csproj", "src/Domain/"]
COPY ["src/Infrastructure/ApiFullTemplate.Infrastructure.csproj", "src/Infrastructure/"]

RUN dotnet restore "src/Api/ApiFullTemplate.Api.csproj"

# Copy everything else and publish
COPY . .
WORKDIR "/src/src/Api"
RUN dotnet publish "ApiFullTemplate.Api.csproj" -c Release -o /app/publish --no-restore

# ── Runtime stage ──────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final

# Non-root user for security
RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
WORKDIR /app

COPY --from=build /app/publish .

# Ensure the non-root user owns the files
RUN chown -R appuser:appgroup /app
USER appuser

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

HEALTHCHECK --interval=30s --timeout=5s --start-period=15s --retries=3 \
  CMD curl -f http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "ApiFullTemplate.Api.dll"]
