# Operational runbook specifications

Version: 0.6 | Date: 21 October 2026 | Status: Draft. Commands require environment inventory

Each runbook must identify the owner, support hours, trigger and user impact. Include safe diagnostics, corrective actions, escalation, recovery checks and the audit record. Never guess resource IDs. This draft authorizes no destructive commands.

| Runbook | Initial response | Recovery verification |
| --- | --- | --- |
| API/dependency outage | Check synthetic journey, service health, dependency errors and recent release | Journey succeeds. Latency/error rate recovers |
| Outbox backlog | Inspect oldest age, relay health, broker authorization/throttling. Preserve records | Backlog drains without data loss |
| Dead-letter queue (DLQ) replay | Inspect safe metadata. Correct the cause. Authorize a limited replay with the original event ID. | Audit records show replay without duplicate effects |
| Database throttling | Inspect request cost/concurrency/retry. Avoid retry storm | User latency/error and capacity stabilize |
| Advice failure/quota | Inspect safe job/model metadata, quotas and validation outcome | Recoverable jobs terminal. Usage reconciled |
| Photo processing | Check pending intents, content validation and worker health. | Ready and Rejected states match the results. Cleanup removes orphans. |
| Payment/Xero reconciliation | Compare authoritative provider/accounting references, deduplicate | Entitlement/accounting state consistent. No duplicate charge/entry |
| Restore | Use the approved backup procedure in isolation. Include Advisor PostgreSQL and pgvector. | Measure RPO and RTO. Check input snapshots, access, deletion, outbox and commercial replay. |
| Credential compromise | Restrict affected identity, rotate where needed, preserve audit | Exposure closed and affected access reviewed |
| Bad release | Stop promotion. Approved rollback/forward fix | App/database compatible. Critical journeys pass |

Before production, test a restore. Assign responders for alerts. See [observability](../architecture/observability.md), [data](../architecture/data.md), [delivery](../engineering/delivery.md).

## Accepted worker baseline — 20 October 2026

See [asynchronous-processing design](../architecture/asynchronous-processing.md). Each worker uses only its service’s stores. Core CRUD stays synchronous with local outboxes. Durable jobs handle advice and photos asynchronously.

One namespace routes relevant commands/events. Services send telemetry directly outside the business queue. Check capacity and concurrency on the shared plan.

## Shared restore boundary

The platform owns the shared databases ReferenceProjectsDb and Cosmos ReferenceProjects. Coordinate restores and capacity incidents with the platform owner and other affected projects. Aquarium schema ownership and Tracking container ownership do not enable independent physical restores.

Before production, plan how to reconcile outbox and inbox records and deletions across affected projects.

## Development alert response ownership

OBS-03 in [ADR-017](../architecture/decisions/adr-017.md) names the project owner as the initial Development responder. The owner responds as available during normal development hours. No overnight or 24-hour coverage or response guarantee applies.

The owner must still select an email address for actionable alerts. Identify the affected service. Link to safe diagnostics and the recovery procedure. Group repeated alerts. Notify the owner on recovery.

Before the Stage 4 launch, reassess public support and escalation. This draft does not confirm notification setup or delivery.

## Development alert thresholds — accepted 21 October 2026

OBS-04: initial Development investigation triggers, applied only as workloads become operational:

| Signal | Accepted Development trigger |
| --- | --- |
| API failures | HTTP 5xx rate >5% over 10 minutes with at least 20 requests |
| Low-traffic safeguard | At least 5 HTTP 5xx responses within 10 minutes, regardless of percentage |
| Unpublished outbox | Oldest pending record >5 minutes |
| Dead-letter messages | Any increase in DLQ count |
| Waiting commands | Oldest waiting command >10 minutes |
| Worker failures | At least 3 failed processing attempts within 10 minutes, including retries |

Exclude expected validation and access denials from unexpected API failure counts. Review thresholds after observing traffic. Successful processing drives applicable recovery notifications.

Initially, show latency, CPU usage, memory usage and dependency throttling on dashboards. Base alert settings on agreed performance targets and measured behavior of the shared plan. These triggers are not availability guarantees. Exact evaluation cadence, signal scope/aggregation, recovery windows and implementation remain pending.

If the DLQ count increases, check the cause and business state. Get separate authorization before replay. Never replay automatically. See [observability](../architecture/observability.md) and [ADR-017](../architecture/decisions/adr-017.md).
