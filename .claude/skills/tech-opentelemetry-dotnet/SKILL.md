---
name: tech-opentelemetry-dotnet
description: OpenTelemetry observability patterns for .NET — distributed tracing, metrics,
  structured logging, trace context propagation. Use when instrumenting .NET services
  with OpenTelemetry, adding custom spans or metrics, or setting up telemetry pipelines.
metadata:
  category: framework
  extends: platform-dotnet
  tags:
  - opentelemetry
  - tracing
  - metrics
  - observability
  - telemetry
  - dotnet
  - otel
  status: ready
  version: 1
---

# Principles

- Use `ActivitySource` for custom spans — never create raw `Activity` objects without a registered source
- Enrich spans with semantic attributes; never log sensitive data (PII, secrets) to traces
- Propagate W3C trace context (`traceparent`) across all HTTP and messaging boundaries automatically
- Use named `Meter` instances for metrics — counters for events, histograms for durations
- Correlate log entries with trace IDs using the OpenTelemetry logging bridge

# Rules

See [rules index](rules/_sections.md) for detailed patterns.

## Examples

### Positive Trigger

User: "Add distributed tracing and custom metrics to my order processing service using OpenTelemetry."

Expected behavior: Use `tech-opentelemetry-dotnet` guidance, follow its workflow, and return actionable output.

### Non-Trigger

User: "How should I structure my MediatR pipeline behaviors?"

Expected behavior: Do not prioritize `tech-opentelemetry-dotnet`; choose a more relevant skill or proceed without it.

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

1. Identify whether the request clearly matches `tech-opentelemetry-dotnet` scope and triggers.
2. Apply the skill rules and referenced guidance to produce a concrete result.
3. Validate output quality against constraints; if gaps remain, refine once with explicit assumptions.
