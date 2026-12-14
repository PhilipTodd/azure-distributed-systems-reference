# Service boundaries

Version: 0.7 | Date: 20 October 2026 | Status: Proposed

| Service | Responsibility | Owned persistence |
| --- | --- | --- |
| Aquarium | Users, tanks/access, definitions, entitlements, payment/accounting adapters | Azure SQL |
| Tracking | Measurements, maintenance, observations, trends and photo lifecycle | Cosmos and Blob Storage |
| Advisor | Jobs, context assembly, curated retrieval, inference, evaluation metadata | Advisor-owned PostgreSQL with pgvector: relational state and curated retrieval (accepted) |

Billing starts as a separate module in Aquarium. Moving it to another service requires an architecture decision record (ADR). Each service owns a separate Async Worker Function App for its data. These workers replace the generic Event Processor. Tracking runs photo functions in its worker.

## Components

- Aquarium: endpoints, access policy, tank/definition modules, entitlement/billing adapter, persistence and outbox relay.
- Tracking: endpoints, validation, write/query handlers, bounded upload endpoint, photo worker, persistence and outbox relay.
- Advisor: job API, quota reservation, context builder, retrieval/model adapters, output validator and job worker.

API and Infrastructure depend on Application. Application depends on Domain. Domain has no dependency on HTTP, Azure or object-relational mapping (ORM). Use separate projects only where useful.

## Service collaboration

- No direct cross-service database reads or writes.
- Tracking gets access/definitions from Aquarium.
- Advisor gets authorized profile/entitlement from Aquarium and history from Tracking.
- Authenticate workloads. Pass verifiable actor and tank context. Never trust user ID headers from clients.
- If the authority is unavailable, deny access. This protects isolation at the cost of availability.
- Later projections require freshness and revocation design.
- Tracking owns latest-reading queries. Do not duplicate them in Aquarium initially.
- No distributed transaction across services. Use local transactions and recoverable workflows.

The full product targets three services. Advisor deployment can wait until the later AI stage. Never deploy a nonfunctional service solely to meet a count.

## Accepted refinements

Tracking receives photo binaries through Azure API Management (APIM). It enforces the 5,242,880-byte cap before writing to Blob and owns processing and status. Browsers cannot upload directly to Blob.

Advisor uses PostgreSQL for jobs, results, quotas, request snapshots and retrieval of curated references and embeddings. The design excludes separate Advisor Azure SQL and AI Search services. Aquarium retains Azure SQL. Other proposals keep their existing status.

## Accepted asynchronous baseline — 20 October 2026

Core writes commit synchronously with local outbox entries. Read APIs query their own stores directly. Aquarium and Advisor never write to Tracking Cosmos. Workers relay outbox messages and handle approved deferred work. One Service Bus namespace supplies separate queues and subscriptions.

The three Function Apps target the existing shared App Service Plan subject to compatibility and capacity checks. Separate apps still share compute scaling. See the [async architecture](asynchronous-processing.md) and [approval record](../engineering/authorised-decisions-2026-10-20.md).

## Accepted parameter ownership and ingestion validation

Under ADR-023, Aquarium owns SQL definition records, revisions, rules and tank selections. Tracking calls Aquarium once per new panel with all definition IDs, revisions and trusted actor and tank context. It applies the authoritative rules before committing the panel and outbox together.

Reject stale definitions. If the dependency fails, reject the submission and preserve input for retry. The user interface gets definitions from Aquarium and historical readings from Tracking. Commercial module boundaries retain their separate decision status.

## Accepted shared data hosting

The platform owns the databases, capacity and service tiers. Aquarium owns its schema, tables and migrations in ReferenceProjectsDb. Its runtime API and worker can access only that schema.

Tracking owns its containers, indexes and data lifecycle in the Cosmos database ReferenceProjects. Tracking uses /tankId as the partition key. Its API and worker have access only to their containers. Shared hosting preserves service ownership and prohibits direct access to another service's tables. See [ADR-024](decisions/adr-024.md).

## Accepted Development hosting

Each API runs as a separate containerized App Service app alongside worker Function Apps on the shared Linux plan. Each app has its own identity, configuration and deployment. Apps share compute capacity.

Browsers call APIs through APIM. Internal calls require verified source rules and workload and actor authorization (ADR-026). ADR-027 governs configuration and secrets.

## Accepted internal structure and stack

ADR-002 defines Domain, Application, Infrastructure and API or Functions hosts. The API and worker in each service share Application and Domain code. Domain has no vendor, persistence or HTTP dependencies. Application defines narrow interfaces. Infrastructure adapts clients. Hosts assemble dependencies.

Share only basic technical utilities across services. The design does not require an interface or repository for every class.

ADR-028 selects .NET 10, C# 14 and Entity Framework Core 10 for relational storage. Tracking Infrastructure uses the Cosmos SDK directly. Check isolated Functions compatibility, exact patches and providers. The frontend baseline uses an Angular 22 single-page application, strict TypeScript and Vitest.

## Accepted service separation - 26 October 2026

The human owner approved the Aquarium, Tracking and Advisor service separation in ADR-001. Other proposals in this document retain their existing status. Detailed commercial/module boundaries and release scheduling are separate decisions.
