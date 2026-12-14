# User stories and acceptance scenarios

Version: 0.3 | Date: 20 October 2026 | Status: Draft

| ID | Story | Requirement | Acceptance scenarios |
| --- | --- | --- | --- |
| US-001 | Owner records a test panel | FR-003 | Tracking saves the entire valid panel atomically. It rejects incompatible units. The same idempotency key and payload return the original outcome. A broker outage preserves accepted readings. |
| US-002 | Owner corrects a reading | FR-004 | Tracking keeps the prior revision. A stale ETag returns 412. The UI preserves the attempted input. |
| US-003 | Owner inspects a trend | FR-005, FR-008 | Filters and time order match the request. Gaps remain visible. Overlays use effective time. Correlation does not imply causation. |
| US-004 | Owner completes maintenance | FR-006, FR-007 | The plan changes state once and links to the completion history. Repeating the command cannot duplicate completion. |
| US-005 | Premium owner requests advice | FR-011, FR-014 | Check owner/entitlement/quota. Disclose stale/missing data. Recover from outage. History shows submitted snapshot after source edit. No photo context |
| US-006 | Owner attaches photo | FR-010 | Tracking rejects actual payload above 5,242,880 bytes. No browser upload SAS. Unsafe/unprocessed content unavailable. WebP dimensions/crop/pad correct. Original retained |
| US-007 | Owner configures tank | FR-002 | Valid timezone accepted. Volume positive if supplied. Another owner gets no tank disclosure |
| US-008 | Operator recovers failed work | NFR-004, NFR-006 | Diagnose with safe telemetry. Replay idempotently. Record actor/reason. Check recovery |

All stories require negative owner-isolation scenarios. Add issues, implementation and PR references only when they exist. Scheduling, billing and deletion stories need expansion before work on those features starts.

## US-009 — Configure parameters and validate a panel

Status: Accepted story intent/interaction under ADR-023. Detailed thresholds/schema remain Draft. Requirements: FR-002/003. Correction semantics also relate to FR-004.

As an aquarium owner, I want to select the parameters I track and define additional parameters with explicit units, so that measurement entry suits my aquarium.

Acceptance baseline:

- Select built-in parameters or create custom definitions with name, quantity/analyte basis, allowed unit and validation rules.
- Keep definition identity stable and scientific revisions resolvable. Retire definitions without losing historical readings.
- Entry UI retrieves the tank's selected definitions and revisions from Aquarium.
- Submit a panel to Tracking, not an independently trusted definition object.
- Tracking batches all definition references into one direct Aquarium validation-context call and applies trusted rules.
- Invalid panel/ownership or stale definition prevents the entire panel write. Explain how to correct the errors. Keep the user’s input.
- Aquarium outage prevents new panel/outbox persistence. Controlled retry can succeed after recovery.
- A valid panel persists atomically with its idempotency/outbox records. Publication remains asynchronous.

Verification includes mixed-validity panels, stale/retired/unselected definitions, incompatible units, duplicate references, cross-owner requests and dependency failure. Exact rule values and error-schema mapping require contract review.
