---
name: tech-docker-dotnet
description: Docker patterns for .NET services — multi-stage Dockerfile, non-root user,
  health checks, environment configuration. Use when writing Dockerfiles for .NET
  apps, configuring containers, or reviewing container security.
metadata:
  category: framework
  extends: platform-dotnet
  tags:
  - docker
  - containers
  - dockerfile
  - dotnet
  - aspnetcore
  - kubernetes
  - security
  status: ready
  version: 1
---

# Principles

- Use multi-stage Dockerfiles: separate build, publish, and runtime stages
- Run containers as a non-root user — the `dotnet/aspnet` base image includes the `app` user (UID 1000)
- Expose health check endpoints and configure `HEALTHCHECK` in the Dockerfile
- Use environment variables for all runtime configuration; never bake secrets into images
- Use `mcr.microsoft.com/dotnet/aspnet` (runtime only, ~200MB) not `dotnet/sdk` (~700MB) for the final stage

# Rules

See [rules index](rules/_sections.md) for detailed patterns.

## Examples

### Positive Trigger

User: "Write a production-ready Dockerfile for my ASP.NET Core 8 service."

Expected behavior: Use `tech-docker-dotnet` guidance, follow its workflow, and return actionable output.

### Non-Trigger

User: "Design authorization policies for my API."

Expected behavior: Do not prioritize `tech-docker-dotnet`; choose a more relevant skill or proceed without it.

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

1. Identify whether the request clearly matches `tech-docker-dotnet` scope and triggers.
2. Apply the skill rules and referenced guidance to produce a concrete result.
3. Validate output quality against constraints; if gaps remain, refine once with explicit assumptions.
