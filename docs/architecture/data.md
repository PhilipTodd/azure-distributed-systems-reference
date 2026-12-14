# Data architecture

Version: 0.9 | Date: 26 October 2026 | Status: Draft specification with the approvals below

## Approval scope

[DEC-04–09](../engineering/authorised-decisions-2026-10-19.md) record the initial approvals. On 20 October, the owner accepted local transactional outboxes and store ownership (ADR-003/007). ADR-005/024 cover /tankId partitioning and shared hosting for schemas and containers. Indexes, detailed settings and other outstanding proposals still need approval.

## Aquarium — Azure SQL

Each tank has one owner. Aquarium uses the Aquarium schema in the shared platform database ReferenceProjectsDb. The schema contains Users, Tanks, TankAccess, ParameterDefinitions, ParameterDefinitionRevisions, Entitlements, BillingEvents, AccountingSync, Outbox and Inbox. Migrations and Entity Framework (EF) migration history stay in that schema.

Aquarium needs no separate SQL database. Restrict runtime access to the Aquarium schema. Delegate deployment and migration permissions separately.

## Advisor — PostgreSQL with pgvector

Advisor owns one PostgreSQL database with pgvector on a Flexible Server that the platform owns (ADR-024). This replaces the proposed Advisor SQL and Azure AI Search services.

Relational tables include AdviceJobs, AdviceResults, AdviceInputSnapshots, QuotaReservations, Outbox and Inbox. ReferenceSources, ReferencePassages and Embeddings store knowledge with source, version and approval metadata.

Use pgvector for embedding similarity searches with metadata filters. Only Advisor writes its data directly. Design and test the data types, embedding dimensions and model, vector index, migrations, connection pooling and sizing.

The relational baseline uses EF Core 10. Before implementation, select and pin a compatible PostgreSQL provider. Do not assume SQL Server migrations work on PostgreSQL.

AdviceInputSnapshots retain the submitted parameter values, units, qualifiers, measurement times and source revisions. Never substitute current readings for the inputs to historical advice. Apply the eventual privacy, deletion and retention policies to snapshots.

Keep curated knowledge separate from private tank history. Exclude photos and image embeddings from artificial intelligence (AI) context.

Use a local PostgreSQL transaction for job/quota/outbox work where designed. Do not imply exactly-once model calls.

## Tracking — Cosmos

Tracking owns containers in the platform's ReferenceProjects database. The accepted partition key is /tankId. Use globally unique generated IDs. A partition key grants no access.

Typed records include panels, revisions, tasks, events, observations, dosing and photo metadata. Tracking also stores idempotency records, inbox entries and immutable outbox records.

Index type, effective time, parameter and task state as needed. Exclude text that queries never use. Before production, test growth, hotspots, cost and spare capacity. Design acceptance does not confirm test results.

For a transactional batch, keep state and outbox records in one container and one logical partition. The relay can send duplicates. Consumers detect duplicates and use entity revisions. Never expire unpublished events.

[Microsoft Cosmos transactional outbox guidance](https://learn.microsoft.com/en-us/azure/architecture/databases/guide/transactional-out-box-cosmos) describes the same-partition write/change-feed approach.

## Photos — private Blob Storage

- Tracking receives each binary through its authorized API, with actual file bytes capped at 5,242,880.
- The proposed design buffers a limited amount of data to check size before any Blob write. Check the implementation and storage quotas. Never buffer an unlimited request body.
- Keep only complete uploads within the limit as private originals in quarantine. Validate content before marking a photo Ready.
- Preserve the original bytes for future processing. Restrict access to originals. Never expose embedded metadata in public derivatives.
- Apply the original orientation before creating both WebP images. Crop the thumbnail to 400 x 400. Pad the hero to 1200 x 800. Generate each directly from the original.
- Strip metadata from both images. Record the processing version, dimensions and Blob references. Mark the photo Ready only after durable storage of both images and metadata.
- Generated paths and idempotent processing prevent collisions/duplicate records. Reconcile storage/metadata failures and partial derivatives.
- The future gallery opens the hero image when the user selects a thumbnail.
- Original retention, source formats, decoded pixel limits, encoding quality, padding color, crop alignment and upscaling remain open. The earlier 10 MB proposal no longer applies.

## Lifecycle and recovery

Approve retention for each data class. Approval to retain originals for reprocessing preserves owner deletion and privacy requirements. Apply exports and deletions to snapshots, originals, derivatives and derived stores. Reconcile deletions after a restore.

Test how Aquarium SQL, Cosmos and Advisor PostgreSQL recover. Include the vector extension, indexes and history snapshots. Reconcile original photos and derivatives. Test outbox replay. Check that replay never repeats a commercial operation.

Assign each migration a version. Test forward repairs. Application rollback cannot undo destructive data changes.

## Accepted write/worker ownership — 20 October 2026

Tank, measurement, maintenance and observation writes commit synchronously in the owning store with the local outbox. Workers publish outbox records. Advice and photo handlers update only their service's jobs, state and history.

Tracking Cosmos is the Tracking History Store. Aquarium and Advisor cannot write events to it. Keep telemetry separate. An optional timeline projection requires an approved use case and a Tracking consumer. See the [async architecture](asynchronous-processing.md).

## Accepted measurement-panel design — 20 October 2026

ParameterDefinitions is the proposed Aquarium SQL table name. Each definition has a GUID, versioned validation rules and units, and tank associations. Tracking stores one tank and measurement time per panel. Each reading in the array includes the definition ID, revision, value, unit and qualifier.

References across SQL and Cosmos are logical. Neither database enforces a foreign key across services. Preserve scientific revisions. Display snapshots for individual readings remain proposals.

Before a new panel transaction, Tracking sends all references in one authorized call to Aquarium. If definitions are stale or invalid, or validation data is unavailable, Tracking saves neither partial data nor an outbox entry. See [ADR-023](decisions/adr-023.md). ADR-005 specifies /tankId and atomic writes in one container and partition. ADR-024 defines shared database and container ownership.

## Accepted shared-host isolation

The platform owns ReferenceProjectsDb and the Cosmos database ReferenceProjects. Parameter Pilot owns the Aquarium schema and Tracking containers. Do not change other applications' schemas, containers or shared throughput. Logical ownership does not give each application independent capacity or restores.

In Cosmos, state and outbox records must share both a container and tankId. Matching partition keys across containers cannot support an atomic transaction. See [ADR-024](decisions/adr-024.md) and the [inventory](../infrastructure/platform-inventory.md).

## Accepted persistence implementation boundary

Tracking Infrastructure uses the Azure Cosmos DB .NET SDK directly and excludes the EF Core Cosmos provider (ADR-028). Domain and Application depend on narrow interfaces. Each API shares use cases with its own worker (ADR-002). Relational stores use EF Core 10 and compatible providers.

Exact versions, queries, indexes and recovery settings remain open. This document introduces no migration or executable persistence code.

## Definition consistency — accepted 21 October 2026

See the current rules in the [measurement-panel submission contract](../api/aquarium-validation-contract.md#definition-consistency--accepted-21-october-2026). Approval history remains in the [21 October decisions](../engineering/authorised-decisions-2026-10-21.md).

## Accepted measurement versioning — 26 October 2026

[ADR-006](decisions/adr-006.md) covers measurement versions only. It excludes full event sourcing. A stable measurement ID groups versions with unique record IDs. Each version has an Active, Superseded or Deleted status and structured, append-only History entries.

A correction supersedes the current version and creates its replacement atomically. Restoration creates a new version. Use optimistic concurrency and detect retries by operation ID. Preserve user input on conflicts. Validate the resulting panel before commit. Change measurement time only for an explicit correction.

Current charts, reports and calculations use Active versions. Historical advice retains exact input values and version IDs. Initially keep all measurement versions and history without automatic expiry. Review this policy before production.

Before implementing permanent erasure, define permissions and how to handle dependent snapshots. These rules do not extend to other Tracking record types. Check physical storage for panels and versions and transaction feasibility within existing ownership and partition boundaries. See the [approval record](../engineering/authorised-decisions-2026-10-26.md).
