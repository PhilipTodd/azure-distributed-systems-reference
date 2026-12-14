# Asynchronous processing and service-owned workers

Version: 0.4 | Date: 21 October 2026 | Status: Accepted design baseline with implementation settings pending

Approval: [ASYNC-01–08](../engineering/authorised-decisions-2026-10-20.md). Canonical diagrams remain in [Structurizr](structurizr/workspace.dsl).

## Write and read semantics

Create, read, update and delete operations run synchronously for tanks, configuration, measurements, maintenance and observations. The owning service checks access and validates each write. It commits local state and outbox records together before returning success.

Reads query the owning store, so saved records are available before message delivery. Contracts still need to address concurrent edits, entity tags (ETags) and duplicate submissions.

A write can commit during a Service Bus outage. A timer or change feed starts the owning service's outbox relay. The relay never depends on the unpublished message to start. After broker acceptance, a crash can cause the relay to send the same message again. Consumers must handle duplicates safely.

Advice and photo processing use durable asynchronous jobs. After durable acceptance, return 202 with the status Location. Show pending, running and terminal states. Bulk ingestion falls outside the first release. It needs separate approval and requirements for job status and backpressure.

## Worker responsibilities

| Function App | Owned stores | Initial functions / later work |
| --- | --- | --- |
| Aquarium Async Worker | Aquarium SQL | Outbox relay and approved deferred tasks, integrations and projections as needed |
| Tracking Async Worker | Tracking Cosmos and Blob | Outbox relay, photo commands, approved WebP derivatives, status and history |
| Advisor Async Worker | Advisor PostgreSQL | Outbox relay, advice commands, scoped context APIs, pgvector, Foundry inference and persistence |

APIs and workers can share domain and application rules within their service. Each service controls its own persistence. Aquarium and Advisor must never append directly to Tracking history. Tracking may consume a published event to build its own projection when a product use case requires it.

## Terminology

Tracking History Store (formerly Parameter Event Store) holds product history. Integration events travel through Service Bus/outboxes. Diagnostics go to observability. Neither history records nor delivery logs establish full event sourcing.

## Namespace and entity map

One Service Bus namespace contains the following logical entities. These draft names do not confirm deployment.

| Entity | Sender | Receiver |
| --- | --- | --- |
| aquarium-events topic | Aquarium outbox function | Consumer-specific subscriptions only for justified use cases |
| tracking-events topic | Tracking outbox function | Consumer-specific subscriptions only for justified use cases |
| advisor-events topic | Advisor outbox function | Consumer-specific subscriptions only for justified use cases |
| tracking-photo-commands queue | Tracking outbox function | Tracking photo function |
| advisor-advice-commands queue | Advisor outbox function | Advisor advice function |

GenerateAdvice.v1 and ProcessPhoto.v1 are commands for specific recipients. PhotoUploadCompleted.v1 records a fact. Never start the same work independently from both a command and an event.

Add command queues only for approved tasks. Aquarium can handle commands when needed. It needs no placeholder handler at startup.

Filter each subscription by event and version. Workers on one queue or subscription compete for messages. Give each subscriber a separate subscription if it needs its own copy. Where the broker supports it, limit send, listen and manage permissions to individual entities.

## Recovery and backpressure

Keep outbox records until delivery succeeds. Consumers detect duplicates by stable message or event ID. Where possible, commit local inbox entries and state together.

For long photo or model jobs, use time-limited leases and renew locks. Make processing resumable and idempotent. Timeouts, concurrency, prefetch and delivery settings remain open.

Limit retries to transient failures. After a permanent failure or the last retry, move the message to a dead-letter queue (DLQ). Use safe reason codes. Preserve message identity on replay. Record the operator, reason and outcome.

Protect original request snapshots and personal data in payloads and logs. The design guarantees neither global ordering nor exactly-once effects in external AI or accounting systems.

## Hosting and scale tradeoff

The initial target for all three Function Apps is the platform's existing dedicated App Service Plan. Before deployment, check ownership, operating system, tier, runtime, extensions, capacity, deployment permissions and Always On. The design does not assume consumption billing or independent automatic scaling per queue.

Workers and other applications compete for the same resources. Limit processor and memory use for photos, concurrent model calls and database connections. Monitor queue age, job duration and API latency.

During load tests, define measurable thresholds for moving an application to separate approved compute. The shared plan limits initial cost. Its capacity for high traffic still needs testing.

## Telemetry

Every API and worker sends OpenTelemetry directly. Pass W3C trace context in message properties. Distinguish event IDs from message IDs. Link retries and replays to the original cause. Do not create a Service Bus queue solely for logs.

## Acceptance evidence

- Broker outage after synchronous write: saved data readable and outbox pending.
- Publish then crash: duplicate delivery has one business outcome.
- Filter and fan-out tests deliver copies only to intended subscribers.
- Role-based access control (RBAC) tests deny each worker access to stores outside its service.
- Tests cover retries, leases, poison messages, the DLQ and replay without loss of source data.
- Slow image or model jobs under load meet agreed API targets. Report shared capacity limits.
- Recovery restores local state, outbox and inbox records without duplicate commercial effects.

Advisor uses pgvector for retrieval and saves results, quotas and snapshots in PostgreSQL.

[Functions Dedicated hosting](https://learn.microsoft.com/en-us/azure/azure-functions/dedicated-plan) documents Always On requirements and plan sharing.

[Service Bus queues/topics/subscriptions](https://learn.microsoft.com/en-us/azure/service-bus-messaging/service-bus-queues-topics-subscriptions) documents competing consumers and fan-out.

## Accepted workload/actor authorization

ADR-009 accepts managed identities for workers and trusted references to the originating user and tank. Derive actor references from validated server context. Never trust unsigned browser input. A service identity alone grants no general access to tanks.

Check ownership and applicable entitlements before protected work and before releasing results. Keep bearer tokens out of persistent messages and diagnostics. Specify allowed issuers, audiences, application permissions and delegation separately for customer and workload tokens before implementation. If a dependency fails, keep work recoverable without taking unauthorized action.

## Accepted durable job context

ID-13 in [ADR-009](decisions/adr-009.md) makes the service job the authoritative record. The API checks customer access to the tank. It saves the job and local outbox entry atomically. The job includes the internal actor, tank, operation and relevant immutable inputs.

The command references the job. The worker authenticates with its managed identity and checks the command against its own job record. Restrict senders. Reject forged or inconsistent references. Actor fields in messages alone grant no authority. Never persist customer bearer tokens.

Before protected work, check current access and applicable entitlements through Aquarium. Retry temporary failures without losing the work. If access lapses, stop protected work. Authorize result retrieval separately. Exact workload endpoints, permissions and intervals for repeat checks remain open.

The relay may publish a committed fact, such as a measurement event, without another check on the original write. Publication alone never authorizes new protected work.

## Internal worker operations

ID-14 in [ADR-009](decisions/adr-009.md) requires internal worker APIs to check the caller and permission for each operation. Check the actor, tank and action under ID-13. Aquarium checks current access and entitlements. At Stage 5, Tracking supplies authorized history to Advisor.

Workers cannot access neighboring stores or claim unrestricted authority. Exact contracts and settings remain open. API-025 retains synchronous OAuth On-Behalf-Of (OBO) delegation.
