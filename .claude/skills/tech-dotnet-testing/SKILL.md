---
name: tech-dotnet-testing
description: Testing patterns for .NET — xUnit, NSubstitute, FluentAssertions, WebApplicationFactory,
  TestContainers. Use when writing unit or integration tests in .NET, choosing mocking
  strategies, or structuring test projects.
metadata:
  category: framework
  extends: platform-testing
  tags:
  - testing
  - xunit
  - nsubstitute
  - fluent-assertions
  - testcontainers
  - integration-tests
  - dotnet
  status: ready
  version: 1
---

# Principles

- Unit tests test a single class in isolation; integration tests test behavior through the real stack
- Mock at architectural boundaries (interfaces to external systems), not internal implementation details
- Use `FluentAssertions` for readable, maintainable assertions — never bare `Assert.Equal`
- Integration tests use `TestContainers` for real databases, not EF Core InMemory provider
- Use `WebApplicationFactory<TProgram>` for ASP.NET Core integration tests — run through the real pipeline

# Rules

See [rules index](rules/_sections.md) for detailed patterns.

## Examples

### Positive Trigger

User: "Write unit and integration tests for the PlaceOrder command handler using xUnit and TestContainers."

Expected behavior: Use `tech-dotnet-testing` guidance, follow its workflow, and return actionable output.

### Non-Trigger

User: "Set up FluentValidation pipeline behaviors in MediatR."

Expected behavior: Do not prioritize `tech-dotnet-testing`; choose a more relevant skill or proceed without it.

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

1. Identify whether the request clearly matches `tech-dotnet-testing` scope and triggers.
2. Apply the skill rules and referenced guidance to produce a concrete result.
3. Validate output quality against constraints; if gaps remain, refine once with explicit assumptions.
