# Measurement-panel submission and Aquarium validation

Version: 0.11 | Updated: 1 December 2026 | Status: Accepted behaviour and SPEC-02/03 baseline; runtime verification remains separate

## Start here

This is the maintained feature contract for new measurement-panel submissions (API-004/005/025). Read this document and the named schemas first. ADRs retain rationale and approval history. This consolidation changes no accepted behaviour or implementation authority.

| Needed input | Focused reference |
| --- | --- |
| Payload shapes and concrete limits | [SPEC-02 baseline](../engineering/stage-2-readiness-specification.md#accepted-executable-contracts) and [schema bundle](schemas/stage-2.schema.json), selecting PanelCreate, Panel, ReadingInput, DefinitionPair, ParameterDefinition, ValidationRequest, ValidationContext and Problem. |
| Scientific definitions | [SPEC-03 seed baseline](../engineering/stage-2-readiness-specification.md#accepted-scientific-seed-baseline). |
| Profile and tank prerequisite | [Profile/tank contract](tank-and-profile-contract.md). |
| Identity implementation | [ADR-009](../architecture/decisions/adr-009.md), ID-10/12/15; [Stage 1 verification](../engineering/stage-1-completion-checklist.md). |
| Persistence implementation | [ADR-005](../architecture/decisions/adr-005.md), [ADR-007](../architecture/decisions/adr-007.md), [ADR-024](../architecture/decisions/adr-024.md). Tracking owns containers in platform-owned ReferenceProjects. State/idempotency/outbox share one container and /tankId partition; partitioning grants no authorisation. |
| Corrections, deletion and restoration | [ADR-006](../architecture/decisions/adr-006.md). Measurement version/history policy applies; physical version representation and correction HTTP contracts remain separate readiness work. |

## Submission sequence

1. UI discovers selected definitions through API-004 and submits API-005 with a Tracking-audience delegated write token and Idempotency-Key.
2. APIM and Tracking independently validate authentication and permission. Authenticate and check current authority before replay. An authorised equivalent replay returns the original outcome without another panel; a new submission follows the remaining steps.
3. Tracking obtains an Aquarium-audience OBO token using its registered certificate, then makes one direct API-025 batch call for all distinct definition ID/revision pairs. No private notes or reading values are needed to retrieve rules.
4. Aquarium validates the delegated permission, approved caller, current owner, completed profile and active selected definitions. Tracking checks trusted origin, tank ID, exact requested-pair coverage, revisions and usable rules, then validates every reading. No partial eligibility, browser-rule fallback, extra profile call or per-reading call.
5. Commit the complete panel, idempotency result and local outbox atomically in the same Tracking container/tank partition. Return success after durable commit. Workers publish the outbox asynchronously; broker acceptance is not panel acceptance.

## UI definition discovery

API-004: GET /api/v1/tanks/{tankId}/parameter-definitions returns the owner-authorised tank-selected definitions, stable GUIDs, current revisions, allowed units, qualifiers and relevant input rules for entry. Use the accepted SPEC-02 schemas and SPEC-03 seed rules. UI validation aids usability; Tracking must independently use trusted Aquarium information.

## Internal batch interaction — API-025

Accepted SPEC-02 route: POST /internal/v1/tanks/{tankId}/measurement-validation-context. The route and ValidationRequest/ValidationContext baseline were accepted on 29 October under SPEC-02. One batched direct call is required per new submission.

Tracking uses OAuth OBO to obtain an Aquarium-specific delegated token for the validated customer request and supplies tank context plus all distinct submitted parameterDefinitionId/definitionRevision pairs. No private notes or reading values need to be sent merely to retrieve rules.

Aquarium validates caller authority, tank access and tank-selected active definitions. A successful response contains authoritative IDs/current revisions, quantity/analyte basis, allowed units/conversions and input rules. Tracking checks submitted revisions and applies the returned rules to every reading.

The batch is all-or-nothing for eligibility: missing/retired/unselected/unknown entries cannot yield a silently partial accepted panel. Do not issue one request per reading or query Aquarium SQL from Tracking.

<a id="accepted-profile-preference-and-minimum-tank-contract--21-october-2026"></a>

## Profile preference and minimum tank contract

PROFILE-01: include completed required profile in authoritative eligibility for measurement entry within the existing once-per-panel Aquarium batch. Incomplete profile denies new panel/outbox creation; UI directs owner to complete the explicit measurement preference. No default and no extra per-reading/per-panel profile call. Use SPEC-02 for accepted response/error details. [Profile contract](tank-and-profile-contract.md).

<a id="initial-parameter-catalogue-and-selection--accepted-21-october-2026"></a>

## Initial parameter catalogue and selection

MEAS-05: Stage 2 offers pH, ammonia, nitrite, nitrate, phosphate, calcium, magnesium and alkalinity. Owner explicitly selects tank definitions; Freshwater/Marine does not silently restrict the catalogue. At least one selection is required before recording a panel. Each panel may contain any non-empty subset of selected parameters; testing every selected parameter is not mandatory. Custom definition creation remains Stage 3. Aquarium owns versioned allowed units/input rules; distinguish invalid input from unusual readings and do not reject merely outside a recommended aquarium range. Use the subsequently accepted SPEC-02/03 rules; seed installation remains implementation work. Authority: [ADR-023](../architecture/decisions/adr-023.md).

<a id="explicit-measurement-units-and-reporting-basis--accepted-21-october-2026"></a>

## Explicit measurement units and reporting basis

MEAS-06: every seeded parameter definition explicitly specifies measured quantity, chemical reporting basis, allowed units, display label and validation rules (numeric format, permitted units and applicable bounds). No ambiguous generic ppm unit. Where reporting basis differs, use separate definition variants, especially for ammonia; the initial eight catalogue names are measurement families, not a restriction to exactly eight scientific definitions. Do not conflate total/free ammonia or elemental/compound reporting bases.

Preserve entered value and unit. Initially chart matching definitions/units together; defer automatic cross-basis conversions until reviewed. Scientific units remain independent of Metric/US customary/UK imperial profile preference. SPEC-02/03 subsequently accepted the concrete baseline; runtime implementation remains separate.

<a id="measurement-panel-contract--accepted-21-october-2026"></a>

## Measurement-panel contract

MEAS-07: measurement-panel submission identifies the tank in the route and checks ownership server-side. Require one offset-bearing measuredAt for the panel; backdating allowed; reject times more than five minutes ahead of server time. readings contains 1–50 entries, no duplicate parameterDefinitionId. Each entry requires definition GUID, positive definition revision, numeric value, explicit unitCode and qualifier (exact, belowDetectionLimit, aboveDetectionLimit). For detection-limit qualifiers the numeric value is the limit, not an exact measurement. Optional panel testMethod max 200 characters and notes max 4,000 characters.

Require an idempotency key: same authorised submission retry returns the original outcome without another panel. Conflicting payload follows the existing conflict policy. Server generates panel ID, recordedAt UTC and revision. Validate the complete panel through the accepted single Aquarium batch and local rules before atomic panel/idempotency/outbox persistence in the same Cosmos container/partition. No partial save. Profile completion, selected-definition eligibility and accepted explicit-unit/basis rules still apply. Use the subsequently accepted SPEC-02/03 concrete baseline; runtime verification remains required.

<a id="submission-errors-and-input-preservation--accepted-21-october-2026"></a>

## Submission errors and input preservation

MEAS-08: use consistent safe error bodies with stable code, explanation, trace ID and field details where applicable. Accepted mappings: 400 malformed request; 401 missing/expired authentication; 403 missing API permission; 404 absent/inaccessible tank without owner disclosure; 409 stale definition revision or idempotency-key payload conflict (distinct codes); 422 invalid readings/time; 503 temporary Aquarium/OBO unavailability. Only temporary OBO/dependency availability failures map to 503; actual authentication/permission failures retain their appropriate 401/403 semantics. Invalid or unusable trusted dependency responses fail closed without claiming a saved panel.

UI retains input for same-user reauthentication/retry, subject to ID-10 clearing on account change/sign-out. Refresh stale definitions while preserving entered values for review; never auto-resubmit after rules change. Field validation saves nothing. Permission/inaccessible-tank responses explain failure safely without exposing neighbour data. Do not expose tokens, internal exceptions or private dependency payloads. Rate-limit and unexpected-error conventions remain applicable; the table is not an exhaustive HTTP contract. Runtime verification remains required.

## Tracking outcomes — accepted MEAS-08 mapping

| Condition | Accepted outcome |
| --- | --- |
| Valid panel and successful Cosmos transaction | 201; persisted panel and local outbox |
| Stale definition revision | 409, code parameter-definition-revision-stale; refresh UI configuration without discarding input |
| Invalid/unselected/retired definition or incompatible value/unit | 422 with per-reading validation errors |
| Invalid/missing authentication | 401 |
| Missing applicable API permission | 403 |
| Tank unavailable to actor | 404; no cross-owner disclosure |
| Aquarium unavailable, timed out or response unusable | 503, code measurement-validation-unavailable; no panel/outbox written |
| Conflicting idempotency payload | 409 under existing conventions |

These mappings are accepted under MEAS-08; the accepted Problem schema and runtime error mappings still require implementation verification. Fail-closed behaviour, actionable revision rejection and input preservation are accepted. Do not turn a dependency outage into a saved/queued measurement acceptance. Idempotency replay follows existing API conventions.

<a id="definition-consistency--accepted-21-october-2026"></a>

## Definition consistency

MEAS-09: Aquarium validation is the definition-consistency point for a new panel. Aquarium validates submitted revisions and returns authoritative rules; Tracking applies those rules and persists exact definition IDs/revisions with the panel. A definition change after successful validation does not invalidate that accepted panel; the next new submission uses then-current definitions. Retain historical definition revisions so saved readings remain interpretable. A stale revision detected during validation returns the accepted 409 with input preservation.

No second Aquarium validation call or distributed SQL/Cosmos transaction is introduced. This consistency rule is limited to definition changes; it does not waive token validation or tank-ownership checks. Existing fail-closed dependency behaviour and same-container/partition local atomicity remain. Timing/retirement scenarios must be verified; no executable behaviour changed.

## Availability and consistency

Use bounded call timeout/retry settings, still TBD. No initial cache/projection bypass. Preserve definition revisions in Aquarium and IDs/revisions in Tracking; name strings are not identities. A future local projection needs explicit freshness, revocation and version reconciliation.

Validation observes an authorised definition version at call time, not a global SQL/Cosmos transaction. MEAS-09 above accepts validation-time definition consistency for changes between that check and local commit. Cosmos /tankId is now Accepted under ADR-005, with Tracking containers in shared ReferenceProjects (ADR-024); optional per-reading definition display snapshot remains Proposed.

<a id="accepted-obo-authentication-refinement"></a>

## Delegated authentication

ID-12/[ADR-009](../architecture/decisions/adr-009.md): the synchronous panel-validation call uses OBO and an Aquarium-audience delegated access token. Aquarium validates user/delegated permission, permitted calling application and tank access. The incoming Tracking token is not forwarded as Aquarium authentication. ID-15 in the identity section selects the caller, scope and certificate authentication; use Stage 1 evidence for verified setup. Exchange failure fails closed; UI retains input and no new panel/outbox is saved. Use the accepted mapping above.

<a id="stage-2-identity-configuration--accepted-21-october-2026"></a>

## Stage 2 identity configuration

ID-15/[ADR-009](../architecture/decisions/adr-009.md): API-025 requires Aquarium-audience OBO delegation with Aquarium.Read, only the approved Tracking calling application, and current tank ownership. Map validated tid + oid to the internal Aquarium user. Tracking uses registered certificate confidential-client authentication for the exchange. Use Stage 1 identity evidence for configured registrations/certificates and SPEC-02 for accepted schemas.

## Remaining decisions and verification

Bounded timeout/retry values, physical version representation and production workload/index/capacity checks remain readiness work. Seven-day idempotency retention remains proposed; agree expiry before implementation. Optional display/analyte snapshots remain proposed. No second Aquarium check or distributed SQL/Cosmos transaction is introduced.

Verify mixed-invalid panels, duplicate/unknown/retired/unselected definitions, incompatible units, stale revisions, incomplete profiles, cross-owner requests, invalid tokens/scopes/callers, temporary OBO/dependency failures, malformed/partial trusted responses, concurrent definition changes, atomic failure and authorised retries. Verify input preservation and clearing on account changes. JSON Schema alone cannot prove runtime properties.

## Decision provenance

[ADR-023](../architecture/decisions/adr-023.md) retains rationale. Approval history remains in the [21 October decisions](../engineering/authorised-decisions-2026-10-21.md) and [29 October SPEC-02/03 decisions](../engineering/authorised-decisions-2026-10-29.md). Earlier statements that the concrete baseline awaits approval are superseded by those later decisions. Historical verification claims refer to their recorded dates.
