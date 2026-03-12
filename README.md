# ApiFullTemplate

A production-ready **ASP.NET Core 8 Web API** template following **Clean Architecture**, **Domain-Driven Design (DDD)**, and **CQRS** with MediatR. Use it as-is or spin up a renamed copy in seconds with the included PowerShell script.

---

## Table of Contents

- [Technology stack](#technology-stack)
- [Solution structure](#solution-structure)
- [Architecture overview](#architecture-overview)
- [The Orders bounded context (sample)](#the-orders-bounded-context-sample)
- [Getting started](#getting-started)
- [Configuration](#configuration)
- [Running the tests](#running-the-tests)
- [Creating a new project from this template](#creating-a-new-project-from-this-template)
- [Adding a new bounded context](#adding-a-new-bounded-context)

---

## Technology stack

| Concern | Library / tool |
|---|---|
| Framework | ASP.NET Core 8 |
| ORM | Entity Framework Core 8 + Npgsql (PostgreSQL) |
| CQRS | MediatR 12 |
| Validation | FluentValidation 11 |
| Authentication | JWT Bearer (`Microsoft.AspNetCore.Authentication.JwtBearer`) |
| Authorization | Policy-based (`AddAuthorizationBuilder`) |
| Error responses | RFC 7807 Problem Details (`IExceptionHandler`) |
| Observability | OpenTelemetry — traces, metrics, structured logs (OTLP + Console) |
| Health checks | `AspNetCore.HealthChecks.NpgSql` → `/health` |
| Unit tests | xUnit + NSubstitute + FluentAssertions |
| Integration tests | xUnit + Testcontainers (PostgreSQL) + `WebApplicationFactory` |
| Container | Multi-stage Dockerfile (non-root user, `HEALTHCHECK`) |
| Local dev | `docker-compose` (api + postgres:16-alpine) |

---

## Solution structure

```
ApiFullTemplate/
├── ApiFullTemplate.sln
├── global.json                        .NET SDK pin (8.0, latestMinor)
├── docker-compose.yml
├── New-ProjectFromTemplate.ps1        Scaffolding script (see below)
│
├── src/
│   ├── Api/                           ← ASP.NET Core entry point
│   │   ├── Controllers/
│   │   │   └── OrdersController.cs
│   │   ├── Middleware/
│   │   │   └── ExceptionHandlingMiddleware.cs
│   │   ├── Program.cs
│   │   ├── appsettings.json
│   │   ├── appsettings.Development.json
│   │   └── Dockerfile
│   │
│   ├── Application/                   ← CQRS: commands, queries, validators
│   │   ├── DependencyInjection.cs
│   │   ├── Common/
│   │   │   ├── Behaviors/
│   │   │   │   ├── LoggingBehavior.cs
│   │   │   │   └── ValidationBehavior.cs
│   │   │   └── Interfaces/
│   │   │       └── ICurrentUserService.cs
│   │   └── Orders/
│   │       ├── Commands/CreateOrder/
│   │       │   ├── CreateOrderCommand.cs
│   │       │   ├── CreateOrderCommandHandler.cs
│   │       │   └── CreateOrderCommandValidator.cs
│   │       └── Queries/
│   │           ├── GetOrderById/
│   │           └── GetOrders/
│   │
│   ├── Domain/                        ← Pure domain — zero external dependencies
│   │   ├── Common/
│   │   │   ├── AggregateRoot.cs
│   │   │   ├── Entity.cs
│   │   │   ├── ValueObject.cs
│   │   │   └── IDomainEvent.cs
│   │   └── Orders/
│   │       ├── Order.cs
│   │       ├── OrderItem.cs
│   │       ├── OrderStatus.cs
│   │       ├── Events/
│   │       │   └── OrderCreatedEvent.cs
│   │       └── Repositories/
│   │           └── IOrderRepository.cs
│   │
│   └── Infrastructure/                ← EF Core, repositories, auth services
│       ├── DependencyInjection.cs
│       ├── Auth/
│       │   └── CurrentUserService.cs
│       └── Persistence/
│           ├── AppDbContext.cs
│           ├── Configurations/
│           │   ├── OrderConfiguration.cs
│           │   └── OrderItemConfiguration.cs
│           ├── Migrations/
│           └── Repositories/
│               └── OrderRepository.cs
│
└── tests/
    ├── ApiFullTemplate.Unit.Tests/
    │   └── Orders/
    │       └── CreateOrderCommandHandlerTests.cs
    └── ApiFullTemplate.Integration.Tests/
        ├── Infrastructure/
        │   └── IntegrationTestWebAppFactory.cs
        └── Orders/
            └── OrdersEndpointTests.cs
```

---

## Architecture overview

The solution enforces a **strict dependency rule**: inner layers never depend on outer ones.

```
┌─────────────────────────────────────┐
│               Api                   │  HTTP, auth, middleware, DI wiring
│  depends on Application + Infra     │
└────────────────┬────────────────────┘
                 │
┌────────────────▼────────────────────┐
│           Application               │  Commands, queries, pipeline behaviors
│  depends on Domain                  │
└────────────────┬────────────────────┘
                 │
┌────────────────▼────────────────────┐
│             Domain                  │  Aggregates, value objects, events,
│  NO external dependencies           │  repository interfaces
└─────────────────────────────────────┘
         ▲
         │ implements interfaces
┌────────┴────────────────────────────┐
│          Infrastructure             │  EF Core, Npgsql, CurrentUserService
│  depends on Application + Domain    │
└─────────────────────────────────────┘
```

### MediatR pipeline order

Every request flows through:

```
Request → LoggingBehavior → ValidationBehavior → Handler → Response
```

- **`LoggingBehavior`** — logs request name and elapsed time; captures exceptions.
- **`ValidationBehavior`** — runs all `IValidator<TRequest>` instances; throws `ValidationException` (→ 400 Problem Details) if any rule fails.

### Error handling

`GlobalExceptionHandler` implements `IExceptionHandler` (registered via `AddExceptionHandler<T>()`). It maps exceptions to RFC 7807 `ProblemDetails` responses and always includes a `traceId` extension field.

| Exception type | HTTP status |
|---|---|
| `ArgumentException`, `InvalidOperationException` | 400 Bad Request |
| `KeyNotFoundException` | 404 Not Found |
| `UnauthorizedAccessException` | 403 Forbidden |
| anything else | 500 Internal Server Error |

---

## The Orders bounded context (sample)

The `Orders` context ships as a fully working example to copy from when adding your own domains.

```
Order (AggregateRoot)
├── CustomerName  : string
├── CustomerEmail : string
├── Status        : OrderStatus  (Pending → Confirmed → Shipped → Delivered | Cancelled)
├── Items         : IReadOnlyList<OrderItem>
└── TotalAmount   : decimal  (computed)

OrderItem (Entity)
├── ProductName : string
├── Quantity    : int
├── UnitPrice   : decimal
└── LineTotal   : decimal  (computed, ignored by EF)
```

Domain events raised by the aggregate:

| Event | Raised when |
|---|---|
| `OrderCreatedEvent` | `Order.Create(...)` is called |

Available endpoints:

| Method | Route | Auth policy | Description |
|---|---|---|---|
| `GET` | `/api/v1/orders` | `OrdersRead` | Paged list of orders |
| `GET` | `/api/v1/orders/{id}` | `OrdersRead` | Single order by ID |
| `POST` | `/api/v1/orders` | `OrdersRead` | Create a new order |

---

## Getting started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (for `docker-compose` or Testcontainers)

### Run with Docker (recommended)

```bash
docker-compose up
```

The API starts at `http://localhost:8080`. Swagger UI is available at `http://localhost:8080/swagger`.

### Run locally

```bash
# 1. Start only the database
docker-compose up postgres -d

# 2. Run the API (auto-migrates on first start in Development)
cd src/Api
dotnet run
```

### First EF migration

If you have modified the domain and need to create the initial migration manually:

```bash
dotnet ef migrations add InitialCreate \
  --project src/Infrastructure \
  --startup-project src/Api

dotnet ef database update --startup-project src/Api
```

---

## Configuration

All settings live in `src/Api/appsettings.json`. Override per environment via `appsettings.{Environment}.json` or environment variables.

| Key | Default | Description |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | `Host=localhost;Port=5432;...` | PostgreSQL connection string |
| `Jwt:Key` | *(change this)* | HMAC-SHA256 signing key — minimum 32 characters |
| `Jwt:Issuer` | `ApiFullTemplate` | JWT `iss` claim |
| `Jwt:Audience` | `ApiFullTemplate` | JWT `aud` claim |
| `Jwt:ExpiresInMinutes` | `60` | Token lifetime |
| `OpenTelemetry:Endpoint` | `http://localhost:4317` | OTLP collector endpoint |

> **Never commit a real `Jwt:Key` to source control.** Use `dotnet user-secrets` locally and a secrets manager (Azure Key Vault, AWS Secrets Manager, etc.) in production.

```bash
# Store the JWT key as a user secret during local development
cd src/Api
dotnet user-secrets set "Jwt:Key" "your-local-dev-secret-at-least-32-chars"
```

---

## Running the tests

```bash
# All tests
dotnet test

# Unit tests only
dotnet test tests/ApiFullTemplate.Unit.Tests

# Integration tests only (requires Docker for Testcontainers)
dotnet test tests/ApiFullTemplate.Integration.Tests

# With coverage (requires coverlet)
dotnet test --collect:"XPlat Code Coverage"
```

Integration tests spin up a disposable **PostgreSQL container** via Testcontainers — no manual setup required.

---

## Creating a new project from this template

The `New-ProjectFromTemplate.ps1` script at the repo root clones the entire solution under a new name.

### What it does

| Step | Action |
|---|---|
| 1 | Copies all files and folders to `OutputPath\ProjectName`, renaming any file or directory that contains `ApiFullTemplate` in its name |
| 2 | Replaces every `ApiFullTemplate` occurrence in file contents with `ProjectName`, and every `apifulltemplate` (lowercase) with the lowercase version of the new name |
| 3 | Regenerates all project GUIDs in the `.sln` file so the new solution doesn't conflict with the template |
| 4 | Optionally runs `git init` and creates an initial commit (`-InitGit`) |

Files and folders never copied: `.claude/`, `.git/`, `bin/`, `obj/`, `.vs/`, `.idea/`, `TestResults/`, `coverage/`.

### Parameters

| Parameter | Required | Description |
|---|---|---|
| `-ProjectName` | Yes | PascalCase name, e.g. `OrderManagement`. Must match `^[A-Z][A-Za-z0-9]*$`. Used for namespaces, assembly names, `.sln` name, and the database name. |
| `-OutputPath` | No | Destination parent folder. Defaults to the parent directory of the template repo (creating a sibling folder). |
| `-InitGit` | No | Switch. Runs `git init` and an initial commit in the new project. |

### Usage examples

```powershell
# Creates a sibling folder: ..\OrderManagement\
.\New-ProjectFromTemplate.ps1 -ProjectName "OrderManagement"

# Creates C:\repos\InventoryApi\ and initialises a git repo
.\New-ProjectFromTemplate.ps1 -ProjectName "InventoryApi" -OutputPath "C:\repos" -InitGit

# Explicit output path, no git
.\New-ProjectFromTemplate.ps1 -ProjectName "BillingService" -OutputPath "D:\projects"
```

### After scaffolding

```powershell
cd ..\OrderManagement   # or wherever OutputPath\ProjectName is

# Start the stack
docker-compose up

# Create the first migration
dotnet ef migrations add InitialCreate --project src/Infrastructure --startup-project src/Api

# Run tests
dotnet test
```

---

## Adding a new bounded context

Follow the same pattern as `Orders`:

1. **Domain** — add a folder `src/Domain/YourContext/` with your aggregate, value objects, domain events, and `Repositories/IYourRepository.cs`.
2. **Application** — add `src/Application/YourContext/Commands/` and `Queries/` with handlers and validators co-located.
3. **Infrastructure** — add `src/Infrastructure/Persistence/Configurations/YourEntityConfiguration.cs`, a `Repositories/YourRepository.cs`, and register both in `Infrastructure/DependencyInjection.cs`.
4. **Api** — add `src/Api/Controllers/YourController.cs` and map commands/queries via `IMediator`.
5. **Tests** — add unit tests for handlers in `tests/Unit.Tests/YourContext/` and endpoint tests in `tests/Integration.Tests/YourContext/`.
