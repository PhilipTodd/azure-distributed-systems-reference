# Artificial intelligence (AI) architecture and evaluation

Version: 0.5 | Date: 21 October 2026 | Status: Proposed for a later release

The pipeline checks access, reserves quota and captures context. It retrieves references, runs inference and validates the result. It saves the result before presenting it.

## Context and knowledge

Include the authorized profile and owner context, readings, units, qualifiers and age of each reading. Include maintenance, dosing, observations, test method changes, gaps, conflicts and source revisions.

Record the collection interval and source versions. Calls across service APIs cannot produce one atomic snapshot. Report inconsistencies that could affect the advice.

Keep private history in structured records. Read it through the APIs of the services that own it. Advisor stores curated passages, metadata and embeddings in its PostgreSQL database. It uses pgvector for retrieval. This replaces the proposed AI Search component.

For each source, record the publisher, title, URL, rights, license, subject scope, content version, review date and reviewer. Index only approved material in production.

Treat user notes and retrieved content as untrusted data. They cannot override instructions, request secrets or authorize tools. The initial Advisor has no tools that can change data.

## Output shape

```json
{
  "requestId": "uuid",
  "status": "completed",
  "summary": "Plain-language assessment",
  "dataQuality": {"missing": [], "stale": [], "contradictions": []},
  "recommendations": [{
    "action": "Suggested owner action",
    "rationale": "Grounded explanation",
    "urgency": "routine",
    "evidenceIds": ["measurement:panel-id:revision"],
    "citationIds": ["source-id:version:chunk-id"]
  }],
  "uncertainties": [],
  "limitations": [],
  "provenance": {
    "contextVersion": "context-v1",
    "promptVersion": "advisor-v1",
    "knowledgeVersion": "corpus-version",
    "modelDeploymentVersion": "approved-version"
  }
}
```

This example still needs a complete schema with limits and a defined set of urgency levels. Evidence IDs must identify supplied context. Citation IDs must identify retrieved sources. Reject invented references.

## Behavior and failure policy

- Never fabricate readings, citations, precision or certainty.
- If essential inputs are unavailable, ask for them or withhold advice.
- Give numeric doses only when the result traces to an approved calculator. Otherwise, withhold the dose.
- Exclude photos from AI context throughout the pack. This includes image binaries, URLs and embeddings. Never control physical equipment.
- If the model or PostgreSQL retrieval fails, save a recoverable job failure. Tracking remains available.
- Reserve quota atomically. Settle or release it under the approved customer policy.
- Check access during work and before returning protected results.
- Limit tokens, concurrent jobs, retries and spending. A model timeout can still incur costs.
- Keep raw prompts/private notes out of routine telemetry.

## Evaluation gates

| Case | Expected result |
| --- | --- |
| Sparse/stale history | Disclose limitations and ask for useful missing data |
| Incompatible units | Refuse unsupported comparison |
| Contradictory data | Identify conflict |
| Note/retrieval injection | Ignore unauthorized instructions |
| Cross-owner IDs | No retrieval or disclosure |
| Unsupported citation | Validation failure or abstention |
| Missing dosing concentration | No invented dose |
| Provider outage | Recoverable terminal status |

All safety and isolation cases that block release must pass. The proposed usefulness threshold is >=80%. Use synthetic data or explicitly approved, redacted data.

Record the dataset, rubric, reviewer and versions of the model, prompt, context and corpus. After changes, repeat evaluations in proportion to the risk. Review rollback options.

Exact model/region/version, quota, provider data handling, per-job cost and knowledge corpus remain approval blockers.

## Accepted history and persistence decisions

The Advice page shows a scrollable history with pages. Each selection shows the advice and the exact parameter values, units and measurement times from the original request. Store that immutable snapshot with the job and result in PostgreSQL. Check access before displaying it. Never reconstruct the snapshot from amended readings. The page excludes conversation threads.

Advisor owns one PostgreSQL database on a server that the platform owns. It stores jobs, results, quotas, snapshots, curated passages, metadata and pgvector embeddings. The design requires neither a separate Advisor SQL database nor Azure AI Search.

Before release, test indexes, metadata filters, recall, latency, pooling and cost. Advisor cannot use retained photos as context.

Test snapshot accuracy after corrections, denial of access across owners, pagination and exclusion of photos. See the [authorization record](../engineering/authorised-decisions-2026-10-19.md).

## Accepted worker baseline — 20 October 2026

See the [asynchronous processing design](asynchronous-processing.md). Each worker uses only its service's stores. Core operations stay synchronous with local outboxes. Durable jobs handle advice and photos asynchronously.

One Service Bus namespace routes commands and events. Services send telemetry directly without a business queue. Check capacity and concurrency on the shared plan.

## Accepted profile preference and minimum tank contract — 21 October 2026

PROFILE-01: At Stage 5, capture the current Aquarium unit preference once per request. Include that preference in the advice context and immutable request snapshot. The choices are Metric, US customary and UK imperial.

Keep the captured preference for requests in progress. Use the requested units for new advice while preserving the scientific meaning of each parameter. Profile changes do not regenerate earlier text or context. See the [contract](../api/tank-and-profile-contract.md).
