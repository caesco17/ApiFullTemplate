---
name: tech-cqrs
description: CQRS and MediatR patterns for .NET — commands, queries, handlers, pipeline
  behaviors. Use when implementing CQRS with MediatR, designing command/query handlers,
  or building MediatR pipeline behaviors.
metadata:
  category: framework
  extends: tech-ddd
  tags:
  - cqrs
  - mediatr
  - commands
  - queries
  - handlers
  - pipeline-behaviors
  - dotnet
  status: ready
  version: 1
---

# Principles

- Commands mutate state and return nothing or a minimal result (e.g., ID); queries read state and never mutate
- Handlers orchestrate — delegate all business logic to the domain model
- Use pipeline behaviors for cross-cutting concerns (validation, logging, transactions) — not inside handlers
- Dispatch domain events through the aggregate after `SaveChanges()`, not before

# Rules

See [rules index](rules/_sections.md) for detailed patterns.

## Examples

### Positive Trigger

User: "Implement CQRS with MediatR for placing an order, including validation and transaction pipeline behaviors."

Expected behavior: Use `tech-cqrs` guidance, follow its workflow, and return actionable output.

### Non-Trigger

User: "Set up OpenTelemetry tracing for my service."

Expected behavior: Do not prioritize `tech-cqrs`; choose a more relevant skill or proceed without it.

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

1. Identify whether the request clearly matches `tech-cqrs` scope and triggers.
2. Apply the skill rules and referenced guidance to produce a concrete result.
3. Validate output quality against constraints; if gaps remain, refine once with explicit assumptions.
