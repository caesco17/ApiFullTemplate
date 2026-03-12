---
name: tech-efcore
description: Entity Framework Core and Dapper patterns for .NET 8+ — entity configuration,
  migrations, query optimization, read/write separation. Use when working with EF
  Core DbContext, designing entity mappings, writing queries, or choosing between
  EF Core and Dapper.
metadata:
  category: framework
  extends: platform-database
  tags:
  - efcore
  - dapper
  - orm
  - database
  - migrations
  - dotnet
  - queries
  status: ready
  version: 1
---

# Principles

- Configure entities via `IEntityTypeConfiguration<T>` — never use data annotations on domain entities
- Disable lazy loading globally; always load related data explicitly with `Include()`
- Use `AsNoTracking()` on all read-only queries
- Use Dapper for complex reporting queries, bulk operations, or when EF Core query translation is inefficient
- Never edit or delete a migration that has already been applied to any environment

# Rules

See [rules index](rules/_sections.md) for detailed patterns.

## Examples

### Positive Trigger

User: "Design the EF Core entity configuration and migration strategy for my Order aggregate."

Expected behavior: Use `tech-efcore` guidance, follow its workflow, and return actionable output.

### Non-Trigger

User: "How should I set up dependency injection for my service?"

Expected behavior: Do not prioritize `tech-efcore`; choose a more relevant skill or proceed without it.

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

1. Identify whether the request clearly matches `tech-efcore` scope and triggers.
2. Apply the skill rules and referenced guidance to produce a concrete result.
3. Validate output quality against constraints; if gaps remain, refine once with explicit assumptions.
