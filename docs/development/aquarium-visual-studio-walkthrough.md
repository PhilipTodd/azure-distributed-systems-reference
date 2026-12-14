# Aquarium implementation walkthrough — Visual Studio 2026

Created: 2 December 2026. Status: learning handoff and proposed implementation layout. This document does not approve application implementation, architecture changes, deployment or spend.

## Purpose and working approach

The owner will create and implement Aquarium manually in Visual Studio 2026. Codex explains each step, supplies focused examples when requested, reviews the owner's work and helps diagnose problems. Work one checkpoint at a time, explaining the purpose and expected result before giving instructions. Wait for the owner's outcome before advancing.

Use the owner's [AI strategy](../public-jekyll-site/AI-strategy.md). Establish the work in a GitHub issue before implementation. Before you create a pull request (PR), the owner must review, understand and approve the agent's changes. AI-adoption stages in that strategy are distinct from the product-delivery stages in the [delivery plan](../engineering/delivery-plan.md).

For this walkthrough, do not automatically scaffold projects, edit implementation files, install packages or run migrations. Offer instructions for the owner to execute. Read-only inspection and review are appropriate. Announce all Git activity in advance under the repository rules. Commit, push, PR creation, deployment and shared-platform work require applicable owner instructions. Never self-approve or merge into main.

## Read first

| Source | Purpose |
| --- | --- |
| [Root AGENTS.md](../../AGENTS.md) | Current task, Git visibility, ownership and approval rules. |
| [Stage 2 handoff](../engineering/stage-2-start-here.md) | Product-delivery starting point and authoritative inputs. |
| [Aquarium profile/tank work package](../engineering/stage-2-profile-tank-work-package.md) | Proposed first feature assignment and acceptance cases. Get owner authorization. |
| [ADR-002](../architecture/decisions/adr-002.md) | Accepted dependency directions and service-local API/worker reuse. |
| [Profile/tank contract](../api/tank-and-profile-contract.md) | Profile preferences, ownership and tank rules. |
| [Readiness baseline](../engineering/stage-2-readiness-specification.md) and [schemas](../api/schemas/stage-2.schema.json) | Accepted versions, wire contracts and scientific baseline. |
| [ADR-009](../architecture/decisions/adr-009.md) | Customer identity, internal-user mapping, scopes and caller restrictions. |
| [ADR-024](../architecture/decisions/adr-024.md) | Aquarium schema ownership in shared SQL and scoped migration/runtime access. |
| [Local setup](../../local/README.md) | Existing Local dependencies and verified setup commands. |

Use the [submission contract](../api/aquarium-validation-contract.md) when reaching parameter definitions and API-025. Consult the [Structurizr source](../architecture/structurizr/workspace.dsl) before changing architecture documentation. Resolve conflicting authority with the owner rather than selecting a new behavior silently.

## Starting state to verify in the new chat

The repository is `C:\Git\azure-distributed-systems-reference`. At this handoff, `ParameterPilot.slnx` contains solution folders for `src/services` and an empty `OrderService` placeholder, with no application project entries. Existing Stage 1 verifier projects live under `tests/`. They are not the Aquarium product implementation.

The accepted SDK baseline is 10.0.403, targeting `net10.0` with C# 14. Check installed Visual Studio tooling, SDKs and current repository configuration before providing wizard instructions. Do not silently substitute newer dependencies. The preceding review found no root SDK configuration file. Recheck before introducing one because it can affect existing verifier projects.

Do not assume a branch name or PR status. Announce Git actions before you inspect current changes. Preserve unrelated work. Before creating projects, start a task branch from the appropriate reviewed baseline. Check the GitHub issue and confirm that the owner approves the layout and initial scope.

## Proposed target layout

ADR-002 defines the roles below. The owner still needs to confirm project names, paths, test project boundaries and API style.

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

Create folders and abstractions when you implement each feature. Avoid empty scaffolding for future work. Introduce entitlements with the relevant advice or commercial assignment. Keep them outside the initial profile and tank work. Match worker tests to the assigned behavior.

| Project | Project references |
| --- | --- |
| Domain | None. Start without NuGet packages. Preserve independence from HTTP, Azure and persistence. ADR-002 is not an absolute prohibition of every external library. |
| Application | Domain only. Interfaces must not expose EF Core types such as DbSet. |
| Infrastructure | Application and Domain. Implements persistence, messaging and external adapters. |
| API | Application and Infrastructure for composition. Business rules remain outside the host. |
| Worker | Application and Infrastructure for composition. No API project dependency. |

JWT validation and HTTP claim handling belong to the API host. Application consumes a validated identity representation. Infrastructure can resolve it to a stored internal user. Email never establishes ownership. Aquarium validates the incoming delegated OBO token and approved Tracking caller for API-025. Tracking exchanges the token.

Profile measurement preference belongs to the user. Stored tank volumes retain their explicit units. Business state and outbox entries commit in the same SQL transaction. An EF interceptor is an implementation option, not an architectural requirement.

## First checkpoint — create, reference, build and run

1. In Visual Studio Installer, check ASP.NET and web development. Add Azure development when you add the Functions worker. Check compatibility with the accepted .NET SDK and templates.
2. Establish the issue, task branch and owner-approved first checkpoint. Open the existing `ParameterPilot.slnx` rather than creating another solution.
3. Remove the empty OrderService solution-folder placeholder after confirming it remains unused. Add an Aquarium solution folder under src/services. Explain that solution folders do not create physical directories.
4. Add C# Class Library projects named Domain, Application and Infrastructure with the full names above. Set the wizard's parent location to `C:\Git\azure-distributed-systems-reference\src\services\Aquarium`. Check each generated project path. Target .NET 10. Enable nullable reference types and implicit usings. Remove generated Class1.cs files.
5. Add `ParameterPilot.Aquarium.Api` with ASP.NET Core Web API, targeting .NET 10. Use HTTPS and Minimal APIs. Select no generated authentication for the scaffold. Configure the accepted authentication explicitly before adding protected business endpoints.

   Defer container setup to its assignment. Remove weather/sample endpoints.
6. Add the project references from the table through Dependencies → Add Project Reference. Do not add EF Core or Azure packages to Domain/Application to solve reference errors.
7. Set the API as the startup project. Select its HTTPS launch profile. Add only a Development endpoint at `/health/live` that returns a simple success response. Explain that liveness does not establish database or identity readiness.
8. Build the solution. Run it locally. Check that the endpoint responds. Stop the application. Record actual errors and outcomes. Never assume success.

Check that all four projects use the correct locations and dependency directions. Check that the build succeeds. Check the local liveness response. This checkpoint excludes database migrations, protected features, worker activation and Azure deployment. Resolve template differences before you continue.

## Subsequent checkpoints

1. Domain profile/tank rules and meaningful unit tests.
2. Application use cases and narrow interfaces, with focused tests.
3. Local EF Core persistence, schema-scoped migrations, recovery instructions and integration tests. Agree the migration entry point and privileges first.
4. Check External ID validation and internal user resolution with the established configuration and synthetic data. Keep secrets out of chat and source code.
5. Protected profile/tank endpoints, safe errors, idempotency and owner-isolation verification. Include atomic outbox persistence in the applicable mutation implementation.
6. Parameter selection, discovery and API-025 when separately assigned.
7. Isolated Functions worker and outbox publication when assigned. Check package/runtime/hosting compatibility, retries and duplicate handling before activation.

The approved scope and completion criteria still apply to these learning checkpoints. Before you expose business endpoints or test them with real customer data, enforce authentication and permissions. Tracking, SPA work and shared platform changes remain separate assignments.

## Suggested opening message for the new chat

> Read AGENTS.md, docs/AI-strategy.md and docs/development/aquarium-visual-studio-walkthrough.md. Help me confirm the issue, exact project layout and first checkpoint, then walk me through creating Aquarium in Visual Studio 2026 one checkpoint at a time. I will make the changes myself. Explain each step and wait for my result before advancing. Do not implement or publish changes automatically.
