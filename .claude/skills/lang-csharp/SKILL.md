---
name: lang-csharp
description: Modern C# language patterns for .NET 8+ — records, pattern matching, nullable
  reference types, async/await, LINQ. Use when writing C# code, reviewing language
  usage, or enforcing modern idioms.
metadata:
  category: platform
  extends: platform-backend
  tags:
  - csharp
  - dotnet
  - language
  - async
  - nullable
  status: ready
  version: 1
---

# Principles

- Prefer immutable data structures by default; use `record` types for DTOs and value objects
- Enable nullable reference types (`<Nullable>enable</Nullable>`) in every project
- Always pass `CancellationToken` through async call chains
- Prefer pattern matching over type casting and null checks
- Avoid multiple enumeration of `IEnumerable<T>` — materialize with `.ToList()` when iterating more than once

# Rules

See [rules index](rules/_sections.md) for detailed patterns.

## Examples

### Positive Trigger

User: "Review my C# service for modern language usage and async patterns."

Expected behavior: Use `lang-csharp` guidance, follow its workflow, and return actionable output.

### Non-Trigger

User: "Design a Kubernetes deployment for my service."

Expected behavior: Do not prioritize `lang-csharp`; choose a more relevant skill or proceed without it.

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

1. Identify whether the request clearly matches `lang-csharp` scope and triggers.
2. Apply the skill rules and referenced guidance to produce a concrete result.
3. Validate output quality against constraints; if gaps remain, refine once with explicit assumptions.
