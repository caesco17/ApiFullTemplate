---
title: Load JWT Signing Keys From Secrets Management, Never Hardcode
impact: CRITICAL
tags: [jwt, secrets, signing-key, security, key-vault]
---

## Load JWT Signing Keys From Secrets Management, Never Hardcode

JWT signing keys must be loaded from environment variables, Azure Key Vault, or `dotnet user-secrets` (dev only). Never put signing keys in `appsettings.json`, source code, or anywhere that gets committed to version control.

**Incorrect (hardcoded signing key):**

```csharp
// appsettings.json — committed to git, visible to everyone
{
  "Jwt": {
    "SigningKey": "my-super-secret-jwt-key-1234567890"
  }
}

// Code
var key = new SymmetricSecurityKey(
    Encoding.UTF8.GetBytes(config["Jwt:SigningKey"]!));
// Anyone with repo access can forge any JWT
```

**Correct (.NET User Secrets in dev, Key Vault in production):**

```csharp
// Development: dotnet user-secrets set "Jwt:SigningKey" "dev-only-key-not-in-git"

// Production: Azure Key Vault secret referenced via environment variable or managed identity
// Environment variable: JWT__SIGNINGKEY=<secret> (injected by pipeline or Key Vault reference)

// Program.cs — load from configuration (backed by Key Vault in prod)
builder.Configuration.AddAzureKeyVault(
    new Uri($"https://{vaultName}.vault.azure.net/"),
    new DefaultAzureCredential());

// Service registration
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var signingKey = builder.Configuration["Jwt:SigningKey"]
            ?? throw new InvalidOperationException("JWT signing key not configured");

        options.TokenValidationParameters = new TokenValidationParameters
        {
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(signingKey)),
            ValidateIssuerSigningKey = true,
            // ... other validation params
        };
    });
```

**Why it matters:**

A JWT signing key in source control means anyone with read access to the repository (current and former employees, CI systems, third-party integrations) can mint arbitrary JWTs and impersonate any user in the system. Git history is permanent — even if the key is removed, it remains in commit history.

**Guidelines:**
- Development: use `dotnet user-secrets` — stored outside the project directory, never committed
- Production: use Azure Key Vault with Managed Identity (no credentials in code)
- For OIDC providers (Entra ID, Keycloak): use `Authority` — key management is handled by the provider
- Rotate signing keys on a schedule and ensure `ValidateIssuerSigningKey = true` always
- Add `appsettings*.json` patterns to `.gitignore` and use `secrets.json` for local development
