---
name: tech-aspnet
description: ASP.NET Core API patterns for .NET 8+ — controllers, minimal APIs, problem
  details, middleware, versioning. Use when building ASP.NET Core web APIs, designing
  endpoints, or reviewing HTTP layer code.
metadata:
  category: framework
  extends: platform-dotnet
  tags:
  - aspnet
  - aspnetcore
  - api
  - minimal-api
  - controllers
  - http
  - middleware
  status: ready
  version: 1
---

# Principles

- Use Minimal APIs for simple endpoints; use Controllers for complex domains with shared filters/attributes
- Always return `IResult` (Minimal) or `ActionResult<T>` (Controllers) with explicit HTTP status codes
- Use `ProblemDetails` (RFC 7807) for all error responses — never return raw error strings
- Register middleware in the correct order: exception handling → HTTPS redirect → routing → auth → endpoints
- Declare parameter binding sources explicitly: `[FromBody]`, `[FromRoute]`, `[FromQuery]`

# Rules

See [rules index](rules/_sections.md) for detailed patterns.

## Examples

### Positive Trigger

User: "Design the endpoint structure and error handling for my ASP.NET Core API."

Expected behavior: Use `tech-aspnet` guidance, follow its workflow, and return actionable output.

### Non-Trigger

User: "How should I structure my domain aggregates?"

Expected behavior: Do not prioritize `tech-aspnet`; choose a more relevant skill or proceed without it.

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

1. Identify whether the request clearly matches `tech-aspnet` scope and triggers.
2. Apply the skill rules and referenced guidance to produce a concrete result.
3. Validate output quality against constraints; if gaps remain, refine once with explicit assumptions.
