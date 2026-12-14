# Stage 2 work package 01 · Aquarium profile and tank

Status: proposed assignment awaiting owner authorization.

Implement the Aquarium portion of FR-001 and FR-002 needed for an authenticated owner to complete their profile, create a tank and read it back. This package establishes the owner boundary needed by the later measurement-panel journey. [Functional requirements](../requirements/functional-requirements.md) · [Stage 2 handoff](stage-2-start-here.md)

| Input | Read before planning |
| --- | --- |
| Behavior and routes | [Profile and tank contract](../api/tank-and-profile-contract.md) and [accepted route and error table](stage-2-readiness-specification.md#accepted-executable-contracts). |
| Wire schemas | [Stage 2 schema](../api/schemas/stage-2.schema.json), including Profile, ProfileUpdate, TankCreate and Tank. |
| Identity and data | [ADR-009](../architecture/decisions/adr-009.md), [ADR-024](../architecture/decisions/adr-024.md), [delivery and migration access](../infrastructure/delivery-access.md). |

The proposal places the service in `src/services/Aquarium/` and its focused tests under `tests/`. Before implementation, get owner approval for project paths, the Local migration entry point and any additional files. Use the verified Local SQL dependency and synthetic identities for tests. Review schema migrations and exact runtime grants before a Development run. Tracking, the SPA, APIM changes and Development deployment are separate assignments.

## Acceptance cases

- An authenticated owner can read their profile, explicitly select any of the three accepted preferences and read the persisted preference back.
- An incomplete profile prevents tank creation. A valid profile permits a freshwater or marine tank with a valid IANA timezone and optional explicitly unit-labelled volume.
- The owner can retrieve the tank. A second owner receives the contract's unavailable-tank response for the same ID. Missing authentication and missing scope use their distinct contract responses.
- Invalid tank data is rejected. Repeating an authorized create with the same idempotency key follows the accepted replay contract. Preference changes preserve the originally entered volume.
- Tank creation preserves the accepted Aquarium transaction and local outbox boundary. Broker delivery and worker activation follow separate authorized work. [Asynchronous processing design](../architecture/asynchronous-processing.md)

Link each case to its requirement and contract in the implementation PR. Record the actual product build, focused tests and Local migration commands once the projects exist. Include migration recovery steps, test evidence and unresolved decisions. Escalate ambiguity in error semantics, data ownership, or migration privileges before implementation.
