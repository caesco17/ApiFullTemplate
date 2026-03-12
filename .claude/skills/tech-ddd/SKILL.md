---
name: tech-ddd
description: Domain-Driven Design patterns for .NET — aggregates, value objects, domain
  events, repositories. Use when designing domain models, structuring bounded contexts,
  or reviewing DDD tactical patterns.
metadata:
  category: framework
  extends: platform-dotnet
  tags:
  - ddd
  - domain-driven-design
  - aggregates
  - value-objects
  - domain-events
  - bounded-context
  status: ready
  version: 1
---

# Principles

- Aggregates enforce all business invariants — never mutate aggregate state from outside the aggregate
- Value objects are immutable and defined by their attributes, not identity — use `record` types
- Domain events capture what happened in the domain and are raised inside aggregate methods
- Repository interfaces belong to the domain layer; implementations belong to infrastructure
- Keep aggregate boundaries small — reference other aggregates by ID, not by object reference

# Rules

See [rules index](rules/_sections.md) for detailed patterns.

## Examples

### Positive Trigger

User: "Design the Order aggregate with its value objects and domain events following DDD."

Expected behavior: Use `tech-ddd` guidance, follow its workflow, and return actionable output.

### Non-Trigger

User: "Write a Dockerfile for my service."

Expected behavior: Do not prioritize `tech-ddd`; choose a more relevant skill or proceed without it.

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

1. Identify whether the request clearly matches `tech-ddd` scope and triggers.
2. Apply the skill rules and referenced guidance to produce a concrete result.
3. Validate output quality against constraints; if gaps remain, refine once with explicit assumptions.
