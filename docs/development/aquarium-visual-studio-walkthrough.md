# Aquarium implementation walkthrough — Visual Studio 2026

Created: 2 December 2026. Status: learning handoff and proposed implementation layout. This document does not approve application implementation, architecture changes, deployment or spend.

## Purpose and working approach

The owner will create and implement Aquarium manually in Visual Studio 2026. Codex explains each step, supplies focused examples when requested, reviews the owner's work and helps diagnose problems. Work one checkpoint at a time, explaining the purpose and expected result before giving instructions. Wait for the owner's outcome before advancing.

Follow the owner's [AI strategy](../AI-strategy.md). Establish the work in a GitHub issue before implementation. The owner reviews, understands and approves agent-produced changes before a PR is created. AI-adoption stages in that strategy are distinct from the product-delivery stages in the [delivery plan](../engineering/delivery-plan.md).

For this walkthrough, do not automatically scaffold projects, edit implementation files, install packages or run migrations. Offer instructions for the owner to execute. Read-only inspection and review are appropriate; announce all Git activity in advance under the repository rules. Commit, push, PR creation, deployment and shared-platform work require applicable owner instructions. Never self-approve or merge into main.

## Read first

| Source | Purpose |
| --- | --- |
| [Root AGENTS.md](../../AGENTS.md) | Current task, Git visibility, ownership and approval rules. |
| [Stage 2 handoff](../engineering/stage-2-start-here.md) | Product-delivery starting point and authoritative inputs. |
| [Aquarium profile/tank work package](../engineering/stage-2-profile-tank-work-package.md) | Proposed first feature assignment and acceptance cases; obtain owner authorisation. |
| [ADR-002](../architecture/decisions/adr-002.md) | Accepted dependency directions and service-local API/worker reuse. |
| [Profile/tank contract](../api/tank-and-profile-contract.md) | Profile preferences, ownership and tank rules. |
| [Readiness baseline](../engineering/stage-2-readiness-specification.md) and [schemas](../api/schemas/stage-2.schema.json) | Accepted versions, wire contracts and scientific baseline. |
| [ADR-009](../architecture/decisions/adr-009.md) | Customer identity, internal-user mapping, scopes and caller restrictions. |
| [ADR-024](../architecture/decisions/adr-024.md) | Aquarium schema ownership in shared SQL and scoped migration/runtime access. |
| [Local setup](../../local/README.md) | Existing Local dependencies and verified setup commands. |

Use the [submission contract](../api/aquarium-validation-contract.md) when reaching parameter definitions and API-025. Consult the [Structurizr source](../architecture/structurizr/workspace.dsl) before changing architecture documentation. Resolve conflicting authority with the owner rather than selecting a new behaviour silently.

## Starting state to verify in the new chat

The repository is `C:\Git\azure-distributed-systems-reference`. At this handoff, `ParameterPilot.slnx` contains solution folders for `src/services` and an empty `OrderService` placeholder, with no application project entries. Existing Stage 1 verifier projects live under `tests/`; they are not the Aquarium product implementation.

The accepted SDK baseline is 10.0.403, targeting `net10.0` with C# 14. Verify installed Visual Studio tooling, SDKs and current repository configuration before providing wizard instructions. Do not silently substitute newer dependencies. No root SDK configuration file was found during the preceding review; recheck before introducing one because it can affect existing verifier projects.

Do not assume a branch name or PR state from this document. Inspect current changes with advance Git visibility, preserve unrelated work, and establish a task branch from the appropriate reviewed baseline before project creation. Confirm the GitHub issue and the owner's approval of the exact layout and initial scope.

## Proposed target layout

ADR-002 accepts the architectural roles below. Exact project names, physical paths, test project granularity and API style are proposed implementation choices for owner confirmation.

```text
src/services/Aquarium/
├── ParameterPilot.Aquarium.Domain/
│   ├── Users/                    # Internal user, identity mapping, measurement preference
│   ├── Tanks/                    # Tank aggregate, water type, explicitly unit-labelled volume
│   ├── ParameterDefinitions/     # Definitions, scientific revisions and unit rules
│   └── Common/                   # Only primitives actually needed by implemented rules
├── ParameterPilot.Aquarium.Application/
│   ├── Abstractions/             # Narrow persistence, clock and validated-identity interfaces
│   ├── Common/                   # Shared application behaviour when justified
│   └── Features/
│       ├── Profile/
│       ├── Tanks/
│       ├── ParameterDefinitions/ # Includes API-025 validation use case when assigned
│       └── Outbox/               # Framework-independent relay orchestration when introduced
├── ParameterPilot.Aquarium.Infrastructure/
│   ├── Persistence/              # EF Core, Aquarium schema, mappings and scoped migrations
│   ├── Outbox/                   # Stored messages, transactional integration and publisher
│   ├── Identity/                 # Persistence-backed identity resolution adapters
│   └── DependencyInjection.cs
├── ParameterPilot.Aquarium.Api/
│   ├── Endpoints/                # Proposed Minimal API groups
│   ├── Auth/                     # Token validation, validated claims and caller policies
│   ├── Middleware/               # Safe ProblemDetails and correlation handling
│   └── Program.cs
└── ParameterPilot.Aquarium.Worker/ # Add when relay implementation is assigned
    ├── Functions/                # Isolated-worker triggers calling shared use cases
    └── Program.cs

tests/
├── ParameterPilot.Aquarium.Domain.Tests/
├── ParameterPilot.Aquarium.Application.Tests/
├── ParameterPilot.Aquarium.Infrastructure.Tests/
└── ParameterPilot.Aquarium.Api.Tests/
```

Create folders and abstractions as their features are implemented. Empty scaffolding for future capabilities is unnecessary. Entitlements should be introduced with the applicable advice/commercial assignment, not presumed part of the initial profile/tank slice. Worker-specific tests follow the assigned worker behaviour.

| Project | Project references |
| --- | --- |
| Domain | None. Start without NuGet packages; preserve independence from HTTP, Azure and persistence. ADR-002 is not an absolute prohibition of every external library. |
| Application | Domain only. Interfaces must not expose EF Core types such as DbSet. |
| Infrastructure | Application and Domain. Implements persistence, messaging and external adapters. |
| API | Application and Infrastructure for composition. Business rules remain outside the host. |
| Worker | Application and Infrastructure for composition; no API project dependency. |

JWT validation and HTTP claim handling belong to the API host. Application consumes a validated identity representation; Infrastructure can resolve it to a stored internal user. Email never establishes ownership. Aquarium validates the incoming delegated OBO token and approved Tracking caller for API-025; Tracking performs the token exchange.

Profile measurement preference belongs to the user. Stored tank volumes retain their explicit units. Business state and outbox entries commit in the same SQL transaction. An EF interceptor is an implementation option, not an architectural requirement.

## First checkpoint — create, reference, build and run

1. In Visual Studio Installer, verify ASP.NET and web development. Azure development is needed when adding the Functions worker. Verify the accepted .NET SDK and template compatibility.
2. Establish the issue, task branch and owner-approved first checkpoint. Open the existing `ParameterPilot.slnx` rather than creating another solution.
3. Remove the empty OrderService solution-folder placeholder after confirming it remains unused. Add an Aquarium solution folder under src/services. Explain that solution folders do not create physical directories.
4. Add C# Class Library projects named Domain, Application and Infrastructure using the full names above. Set the wizard's parent location to `C:\Git\azure-distributed-systems-reference\src\services\Aquarium` and verify each generated project path. Target .NET 10; enable nullable reference types and implicit usings. Remove generated Class1.cs files.
5. Add `ParameterPilot.Aquarium.Api` using ASP.NET Core Web API, targeting .NET 10. Use HTTPS and Minimal APIs. Select no generated authentication for the scaffold; configure the accepted authentication explicitly before adding protected business endpoints. Defer container setup to its assignment. Remove weather/sample endpoints.
6. Add the project references from the table through Dependencies → Add Project Reference. Do not add EF Core or Azure packages to Domain/Application to solve reference errors.
7. Set API as the startup project and select its HTTPS launch profile. Add only a Development-only `/health/live` endpoint returning a simple success response. Explain that liveness does not demonstrate database or identity readiness.
8. Build the solution and run locally. Verify the endpoint responds and stop the application. Capture actual errors and outcomes; do not infer that it worked.

Acceptance for this checkpoint is four correctly located projects, correct dependency directions, successful build and a local liveness response. No database migration, protected feature, worker activation or Azure deployment is included. Resolve any template differences before proceeding.

## Subsequent checkpoints

1. Domain profile/tank rules and meaningful unit tests.
2. Application use cases and narrow interfaces, with focused tests.
3. Local EF Core persistence, schema-scoped migrations, recovery instructions and integration tests. Agree the migration entry point and privileges first.
4. External ID validation and internal-user resolution, using the established configuration and synthetic test data without copying secrets into chat or source.
5. Protected profile/tank endpoints, safe errors, idempotency and owner-isolation verification. Include atomic outbox persistence in the applicable mutation implementation.
6. Parameter selection, discovery and API-025 when separately assigned.
7. Isolated Functions worker and outbox publication when assigned. Verify package/runtime/hosting compatibility, retries and duplicate handling before activation.

These are learning checkpoints, not a replacement for the approved work-package scope or its completion criteria. Authentication and permission safeguards must be in place before business endpoints are exercised against real customer data or exposed. Tracking, SPA work and shared-platform changes remain separate assignments.

## Suggested opening message for the new chat

> Read AGENTS.md, docs/AI-strategy.md and docs/development/aquarium-visual-studio-walkthrough.md. Help me confirm the issue, exact project layout and first checkpoint, then walk me through creating Aquarium in Visual Studio 2026 one checkpoint at a time. I will make the changes myself. Explain each step and wait for my result before advancing. Do not implement or publish changes automatically.
