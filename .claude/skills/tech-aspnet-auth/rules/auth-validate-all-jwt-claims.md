---
title: Validate All JWT Claims Explicitly
impact: CRITICAL
tags: [jwt, claims, token-validation, security, aspnetcore]
---

## Validate All JWT Claims Explicitly

When configuring JWT Bearer authentication, always validate issuer, audience, lifetime, and signing key. Never disable validation parameters — even in development. Missing validation allows attackers to forge tokens or replay tokens from other environments.

**Incorrect (validation disabled):**

```csharp
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,      // CRITICAL: any issuer accepted
            ValidateAudience = false,    // CRITICAL: any audience accepted
            ValidateLifetime = false,    // CRITICAL: expired tokens accepted
            ValidateIssuerSigningKey = false, // CRITICAL: forged tokens accepted
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes("hardcoded-secret-key")) // also wrong
        };
    });
```

**Correct (all claims validated, keys from config):**

```csharp
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var jwtSettings = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()!;

        options.Authority = jwtSettings.Authority; // validates issuer via OIDC discovery
        options.Audience = jwtSettings.Audience;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.FromSeconds(30) // tight clock skew for security
        };

        // For Entra ID / Keycloak, Authority handles key discovery automatically
        // For symmetric keys, load from Key Vault or environment variable
    });
```

**Why it matters:**

Disabling JWT claim validation allows:
- `ValidateIssuer = false`: tokens from other applications or environments accepted
- `ValidateAudience = false`: tokens intended for other services accepted (confused deputy)
- `ValidateLifetime = false`: expired tokens can be replayed indefinitely
- `ValidateIssuerSigningKey = false`: completely forged tokens accepted

This is a critical security vulnerability — OWASP API Security Top 10, Broken Authentication.

**Guidelines:**
- Never disable any `TokenValidationParameters` validation flags
- Load signing keys from Azure Key Vault, environment variables, or OIDC discovery — never hardcode
- Set `ClockSkew` to `TimeSpan.FromSeconds(30)` — the default 5 minutes is too permissive
- For Entra ID or Keycloak, use `Authority` and let the middleware do key discovery via `/.well-known/openid-configuration`
- Log failed authentication attempts (without the token itself) for security monitoring
