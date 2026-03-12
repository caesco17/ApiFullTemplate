---
name: tech-aspnet-auth
description: ASP.NET Core authentication and authorization patterns — JWT bearer, OAuth2/OIDC,
  policy-based authorization, Entra ID, Keycloak. Use when configuring auth in ASP.NET
  Core APIs, designing authorization policies, or reviewing authentication setup.
metadata:
  category: framework
  extends: tech-aspnet
  tags:
  - authentication
  - authorization
  - jwt
  - oauth2
  - oidc
  - entra-id
  - keycloak
  - aspnetcore
  status: ready
  version: 1
---

# Principles

- Authenticate first, authorize second — never skip or reorder the sequence
- Use policy-based authorization over role checks scattered across code
- Never store secrets (JWT signing keys, client secrets) in source code or appsettings.json
- Validate all JWT claims: audience, issuer, expiry, and any custom claims
- Default to requiring authentication on all endpoints; opt out explicitly with `[AllowAnonymous]`

# Rules

See [rules index](rules/_sections.md) for detailed patterns.

## Examples

### Positive Trigger

User: "Set up JWT authentication and role-based authorization for my ASP.NET Core API."

Expected behavior: Use `tech-aspnet-auth` guidance, follow its workflow, and return actionable output.

### Non-Trigger

User: "Write unit tests for my order service."

Expected behavior: Do not prioritize `tech-aspnet-auth`; choose a more relevant skill or proceed without it.

## Troubleshooting

### Skill Does Not Trigger

- Error: The skill is not selected when expected.
- Cause: Request wording does not clearly match the description trigger conditions.
- Solution: Rephrase with explicit domain/task keywords from the description and retry.

### Guidance Conflicts With Another Skill

- Error: Instructions from multiple skills conflict in one task.
- Cause: Overlapping scope across loaded skills.
- Solution: State which skill is authoritative for the current step and apply that workflow first.

### Output Is Too Generic

- Error: Result lacks concrete, actionable detail.
- Cause: Task input omitted context, constraints, or target format.
- Solution: Add specific constraints (environment, scope, format, success criteria) and rerun.

## Workflow

1. Identify whether the request clearly matches `tech-aspnet-auth` scope and triggers.
2. Apply the skill rules and referenced guidance to produce a concrete result.
3. Validate output quality against constraints; if gaps remain, refine once with explicit assumptions.
