# Event architecture and catalogue

Version: 0.2 | Date: 20 October 2026 | Status: Proposed

| ID | Event | Publisher | Consumer intent |
| --- | --- | --- | --- |
| EVT-001 | TankCreated.v1 | Aquarium | Optional projection |
| EVT-002 | TankAccessChanged.v1 | Aquarium | Approved access-cache holders |
| EVT-003 | MeasurementPanelRecorded.v1 | Tracking | Approved downstream processing |
| EVT-004 | MeasurementPanelCorrected.v1 | Tracking | Derived state |
| EVT-005 | MeasurementPanelDeleted.v1 | Tracking | Derived cleanup |
| EVT-006 | MaintenanceCompleted.v1 | Tracking | Approved downstream processing |
| EVT-007 | PhotoUploadCompleted.v1 | Tracking | Optional approved consumers. ProcessPhoto command starts processing |
| EVT-008 | PhotoProcessingCompleted.v1 | Tracking | Approved notification/projection |
| EVT-009 | EntitlementChanged.v1 | Aquarium | Advisor |
| EVT-010 | AdviceCompleted.v1 | Advisor | Approved notification/projection |
| EVT-011 | UserDeletionRequested.v1 | Aquarium | All data owners |
| EVT-012 | TankParameterDefinitionsUpdated.v1 | Aquarium | No consumer assigned |

GenerateAdvice.v1 is a command on a separate queue, not an event claiming completed work. Catalog entries do not imply deployed consumers. Detailed deletion completion acknowledgements need design before that workflow.

## Topology and reliability

- One Service Bus namespace. Topic per publishing context with consumer-specific filtered subscriptions. Separate Advisor advice and Tracking photo command queues. No all-worker shared queue.
- Local transactional outbox. At-least-once publication/delivery.
- Consumer inbox and state change committed together where possible.
- External side effects need independent idempotency/reconciliation.
- Entity revisions prevent stale overwrite. No global ordering promise.
- Bounded transient retry with jitter. Proposed maximum delivery count ten.
- Poison messages to DLQ. Restricted payload inspection.
- Replay preserves event ID and records operator/reason/result.
- Sessions only when ordering requirement justifies them.
- Breaking type/schema version requires migration. Additive consumers tolerate unknown fields.
- Private notes/history stay out of events. Fetch further context through authorized APIs.
- Dapr deferred. Contracts independent of optional broker abstraction.

See [schemas](schemas.md) and [data reliability](../architecture/data.md).

## Accepted routing and commands — 20 October 2026

Advisor Async Worker receives GenerateAdvice.v1. Tracking Async Worker receives ProcessPhoto.v1. Each app also runs outbox relays on a timer or change feed. Aquarium receives commands only for a specific task or subscription. The broker routes messages only to relevant consumers.

See the [entity map, permissions and recovery](../architecture/asynchronous-processing.md). ADR-008 accepts routing, at-least-once delivery and idempotent handling. The proposed retry count is ten.
