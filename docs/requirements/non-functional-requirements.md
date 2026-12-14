# Non-functional requirements

Version: 0.4 | Date: 21 October 2026 | Status: Draft — NFR-002 latency target and explicit photo limits Accepted. Other numeric targets retain recorded status

| ID | Area | Acceptance target |
| --- | --- | --- |
| NFR-001 | Availability | 99.5% monthly for core authenticated API journeys |
| NFR-002 | Latency | Accepted PERF-01: p95 <=750 ms standard reads/writes separately through APIM including normal dependencies. Detailed boundary below |
| NFR-003 | Load | Previous 50-owner benchmark deferred by owner for reference-project scope. Revisit on commercial viability. Proportionate first-slice verification only |
| NFR-004 | Messaging | p95 publication delay <=30 seconds. Alert when the oldest unpublished event waits >5 minutes. |
| NFR-005 | AI latency | 95% of accepted jobs terminal within 60 seconds under agreed model/load |
| NFR-006 | Recovery | Core-data RPO <=24 hours. RTO <=8 hours. Restore exercise required |
| NFR-007 | Isolation | All cross-owner/tank negative tests pass |
| NFR-008 | Accessibility | Critical journeys pass approved WCAG 2.2 AA review checklist |
| NFR-009 | Privacy | No tokens, upload credentials, private notes or full prompts in normal telemetry |
| NFR-010 | Compatibility | Breaking API/events versioned with migration plan |
| NFR-011 | AI quality | All blocking safety/isolation cases pass. >=80% usefulness pass rate |
| NFR-012 | Cost | Budget unset. Minimise hosting costs through appropriate tiers. Estimate per-advice and environment costs and get approval before provisioning |
| NFR-013 | Retention | Approved schedule for history, photos, advice, audit, backups and deduplication |

The former large-load profile is not an initial acceptance gate. Use representative documents and query shapes in proportionate first-slice verification. Transaction latency measurement includes normal authorization dependencies. Report cold starts and degraded behavior separately rather than hiding them.

Owner: human architect, with product/operations review. Baseline infrastructure budget remains unset. Service SLAs do not establish application availability. Recovery targets must be tested against chosen tiers and backup scope. Alerts require minimum-volume guards and operational owners.

## Accepted cost and upload constraints

Australia East is preferred, subject to actual service availability. No numeric budget is approved. Avoid unnecessary always-on resources and duplicated retrieval services. Compare suitable low-cost tiers against the agreed workload/recovery requirements. User approval for spending remains required.

The maximum photo file size is exactly 5,242,880 bytes. Tracking counts actual file bytes. Request limits must account for multipart overhead separately. A small compressed file can consume substantial memory after decoding. The decoded pixel and resource limits remain open.

## Shared-plan workload verification

Test concurrent API, image and AI work under load. Limit concurrency. Measure CPU, memory and connection pressure. Separate entities and permissions within one namespace. Function Apps on a shared plan cannot scale compute independently. Exact thresholds and settings remain open, and high-volume capacity still needs testing.

## Accepted standard API latency target — 21 October 2026

PERF-01/NFR-002: Standard API reads and writes each target p95 <=750 ms under an agreed representative load. Measure each separately through APIM to the API response. Include normal authorization dependencies, Aquarium panel validation calls and database commits.

Exclude browser network time to the gateway, UI rendering, interactive sign-in, binary uploads and asynchronous AI and image work. Report cold starts and dependency failures separately. Include counts and rates.

This is an engineering target requiring validation, not a showed capacity or production guarantee. If the low-cost shared platform misses it, review implementation/capacity/cost with the owner before changing the target or hosting. Representative load and exact test harness/window remain to agree. Other numeric NFRs retain their existing status.

[Approval](../engineering/authorised-decisions-2026-10-21.md).
