# Architecture decision record (ADR) catalog

Version: 0.17 | Date: 14 December 2026 | Status: Mixed

The authoritative directory for ADRs is `docs/architecture/decisions/`. Each status applies only to the decision in that record. Acceptance does not authorize implementation or approve the entire Engineering & Architecture Pack.

| ADR | Decision subject | Status |
| --- | --- | --- |
| [ADR-001](adr-001.md) | Three service boundaries | Accepted |
| [ADR-002](adr-002.md) | Proportionate Clean Architecture | Accepted |
| [ADR-003](adr-003.md) | Store ownership and cross-service reads | Accepted |
| [ADR-004](adr-004.md) | SQL and Cosmos responsibilities | Partially Accepted |
| [ADR-005](adr-005.md) | Cosmos partition strategy | Accepted |
| [ADR-006](adr-006.md) | History without full event sourcing | Accepted |
| [ADR-007](adr-007.md) | Reliable publication | Accepted |
| [ADR-008](adr-008.md) | Messaging and compatibility | Accepted |
| [ADR-009](adr-009.md) | Customer identity and tank access | Accepted |
| [ADR-010](adr-010.md) | Entitlement authority | Proposed |
| [ADR-011](adr-011.md) | API container hosting | Accepted |
| [ADR-012](adr-012.md) | Service-owned workers | Accepted |
| [ADR-013](adr-013.md) | Deterministic dosing | Proposed |
| [ADR-014](adr-014.md) | Foundry inference selection | Proposed |
| [ADR-015](adr-015.md) | Advisor PostgreSQL persistence and curated retrieval | Accepted |
| [ADR-016](adr-016.md) | Photo upload, limits and derivative lifecycle | Accepted |
| [ADR-017](adr-017.md) | Observability and privacy | Partially Accepted |
| [ADR-018](adr-018.md) | Delivery authority | Accepted |
| [ADR-019](adr-019.md) | Payment provider | Proposed |
| [ADR-020](adr-020.md) | Xero release placement | Proposed |
| [ADR-021](adr-021.md) | Initial tank access model | Accepted |
| [ADR-022](adr-022.md) | Environments, cost and recovery | Partially Accepted |
| [ADR-023](adr-023.md) | Aquarium parameter definitions and validated Tracking measurement panels | Accepted |
| [ADR-024](adr-024.md) | Shared platform ownership, Aquarium schema and Tracking containers | Accepted. ADR-031 clarifies ownership of configuration stores and vaults. |
| [ADR-025](adr-025.md) | Local and Development first, with release environments deferred | Accepted |
| [ADR-026](adr-026.md) | Development APIM ingress and restricted public backends | Accepted approach. Gateway and workload addressing still require a feasibility check. |
| [ADR-027](adr-027.md) | Configuration, secrets and managed-identity access | Accepted. ADR-031 assigns ownership to Parameter Pilot and defers deployment. |
| [ADR-028](adr-028.md) | Backend, Tracking persistence and frontend technology baseline | Accepted baseline. Exact versions and compatibility checks remain open. |
| [ADR-029](adr-029.md) | Hybrid Local dependencies and individual developer identity | Accepted approach. Tool selection and access remain open. |
| [ADR-030](adr-030.md) | Automated testing and browser verification | Accepted approach. Setup and verification remain open. |
| [ADR-031](adr-031.md) | Parameter Pilot ownership of separate App Configuration stores and Key Vaults for each service | Accepted for ownership and isolation. Deployment deferred on 30 October. |

## Acceptance criteria

Before acceptance, review the context and options. Document the consequences. Check readiness. Record the human owner's approval.

Keep the links and history for each superseded decision. Use legacy documents as references until reviewers reconcile them with the current records.

## Approval history

### October 2026

- [19 October](../../engineering/authorised-decisions-2026-10-19.md) - See the authorization record for the scope of the design decisions.
- [20 October](../../engineering/authorised-decisions-2026-10-20.md) - Functions in Tracking Async Worker process photos under ADR-016. The same rules apply to photo derivatives.
- [21 October](../../engineering/authorised-decisions-2026-10-21.md) - ADR-009 includes local registration with an email passcode and defers social sign-on. A shared email address alone does not justify linking Microsoft and customer accounts or granting tank access.
- [26 October](../../engineering/authorised-decisions-2026-10-26.md) - The owner approved the separation into three services. See ADR-001 for the evidence and scope.
- 26 October - The owner accepted current records with an immutable revision and audit history. The owner rejected full event sourcing. See ADR-006 and the 26 October record for correction, audit, concurrency, retention and scope policies. They also describe the remaining work before implementation.
- [29 October](../../engineering/authorised-decisions-2026-10-29.md) - The record covers Stage 2 readiness.
- [30 October](../../engineering/authorised-decisions-2026-10-30.md) - The owner accepted Parameter Pilot ownership and service isolation under ADR-031. The owner deferred deployment until changes to the Parameter Pilot Bicep files.

### November 2026

- [2 November](../../engineering/authorised-decisions-2026-11-02.md) - The owner authorized the Development deployment, including two App Configuration stores and two Key Vaults.
- [3 November](../../engineering/authorised-decisions-2026-11-03.md) - The record covers Local setup preparation and includes the 4 November Stage 1 closeout.
