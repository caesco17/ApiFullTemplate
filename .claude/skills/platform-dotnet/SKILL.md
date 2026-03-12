---
name: platform-dotnet
description: .NET platform patterns — dependency injection, configuration, hosting,
  structured logging. Use when setting up .NET services, configuring DI containers,
  managing app settings, or reviewing service lifetimes.
metadata:
  category: platform
  extends: lang-csharp
  tags:
  - dotnet
  - dependency-injection
  - configuration
  - hosting
  - ilogger
  status: ready
  version: 1
---

# Principles

- Register dependencies by interface, not by concrete type
- Never access raw `IConfiguration` inside business logic — use strongly-typed `IOptions<T>`
- Use `ILogger<T>` with structured (named placeholder) logging; never string interpolation in log calls
- Use scoped lifetime for services that hold per-request state (e.g., DbContext)
- Register health checks for every external dependency

# Rules

See [rules index](rules/_sections.md) for detailed patterns.

## Examples

### Positive Trigger

User: "Set up dependency injection and configuration for my .NET 8 service."

Expected behavior: Use `platform-dotnet` guidance, follow its workflow, and return actionable output.

### Non-Trigger

User: "Write a SQL query to get monthly sales totals."

Expected behavior: Do not prioritize `platform-dotnet`; choose a more relevant skill or proceed without it.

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

1. Identify whether the request clearly matches `platform-dotnet` scope and triggers.
2. Apply the skill rules and referenced guidance to produce a concrete result.
3. Validate output quality against constraints; if gaps remain, refine once with explicit assumptions.
