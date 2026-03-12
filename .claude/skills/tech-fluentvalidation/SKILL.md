---
name: tech-fluentvalidation
description: FluentValidation patterns for .NET — AbstractValidator, rule sets, MediatR
  pipeline integration. Use when writing validators, designing validation rules, or
  integrating FluentValidation with ASP.NET Core or MediatR.
metadata:
  category: framework
  extends: platform-dotnet
  tags:
  - fluentvalidation
  - validation
  - validators
  - dotnet
  - mediatr
  status: ready
  version: 1
---

# Principles

- One `AbstractValidator<T>` per command/request type — never share validators across types
- Validation happens at the application boundary (HTTP or message consumer), not in domain logic
- Use `RuleFor` chains over manual if/else validation checks
- Async validators (database existence checks) are expensive — use them only when synchronous validation is insufficient
- Map `ValidationException` to 422 Unprocessable Entity with field-level errors in the global exception handler

# Rules

See [rules index](rules/_sections.md) for detailed patterns.

## Examples

### Positive Trigger

User: "Add FluentValidation to my CreateOrderCommand and wire it into the MediatR pipeline."

Expected behavior: Use `tech-fluentvalidation` guidance, follow its workflow, and return actionable output.

### Non-Trigger

User: "Design the aggregate root for the Order entity."

Expected behavior: Do not prioritize `tech-fluentvalidation`; choose a more relevant skill or proceed without it.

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

1. Identify whether the request clearly matches `tech-fluentvalidation` scope and triggers.
2. Apply the skill rules and referenced guidance to produce a concrete result.
3. Validate output quality against constraints; if gaps remain, refine once with explicit assumptions.
