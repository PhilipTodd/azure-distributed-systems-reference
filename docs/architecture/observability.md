# Observability architecture

Version: 0.7 | Date: 21 October 2026 | Status: Accepted Local and Development baseline and initial triggers. Other settings remain open.

Use OpenTelemetry for HTTP, persistence, messages and artificial intelligence (AI) calls. Pass trusted W3C trace context through message properties. Keep the event ID distinct from the trace ID. Link delayed processing and replays to the original cause.

Safe fields include service, environment, operation, outcome, duration and error code. Use pseudonymous owner references only when necessary.

Never log tokens, shared access signature (SAS) URLs, full prompts, raw private notes or image content. Keep business and security audits separate from sampled diagnostics. Define retention, sampling and access before production.

| Signal | Current position |
| --- | --- |
| API failures | Accepted OBS-04 thresholds below |
| Oldest unpublished event | >5 min under OBS-04 |
| Dead-letter queue (DLQ) | Any increase under OBS-04 |
| Advice latency | Proposed later-stage alert: sustained NFR-005 breach |
| SQL/Cosmos/PostgreSQL throttling | Dashboard initially, alert threshold pending |
| Billing/accounting | Failed or stale reconciliation |
| Photos | Repeated failure or stale pending processing |
| Cost | Approved daily/monthly thresholds |

AI telemetry includes safe version identifiers for the model, prompt and corpus. Record token counts, cost, latency, validation failures and outcome. Exclude full private context by default.

This example uses workspace-based Application Insights. Check the actual schema before use.

```kusto
AppRequests
| where TimeGenerated > ago(1h)
| summarize Requests = count(), Failed = countif(Success == false),
    P95Ms = percentile(DurationMs, 95)
  by AppRoleName, bin(TimeGenerated, 5m)
| extend FailureRate = todouble(Failed) / Requests
```

Service level objectives (SLOs) measure complete user journeys. See the [runbooks](../operations/runbooks.md) and the Development response policy below for routing, coverage and responsibility.

## Accepted worker telemetry — 20 October 2026

All three APIs and their Async Workers send OpenTelemetry directly. Pass trace context in Service Bus properties. Preserve the original cause across retries and replays. Do not create a business queue solely for tracing.

Compare API latency with message age, backlog and DLQ counts per entity. Monitor outbox age, worker failures, concurrency and shared plan CPU, memory and connections. At this stage, routing, thresholds and retention remained proposals. Container diagrams omit observability for readability.

## Accepted Local/Development baseline

Under OBS-01 in [ADR-017](decisions/adr-017.md), Development exports OpenTelemetry from APIs and workers to shared Application Insights and Log Analytics. Local diagnostics use the console by default. Azure export requires explicit configuration.

Correlate HTTP, outbox and broker activity with structured service, operation, outcome, duration and safe error fields. Monitor API latency and failures, dependencies, outbox age, queue backlog, DLQ counts and worker failures. Exclude tokens, credentials, private notes, images and full request or response bodies. Keep audit records separate.

Separate decisions cover retention, sampling, alerts and responders. This baseline does not confirm instrumentation or deployment. Diagram exclusions remain unchanged.

## Accepted Development diagnostic policy

OBS-02 in [ADR-017](decisions/adr-017.md) targets 30 days of diagnostic retention. This depends on table support and shared platform approval. Initially retain 100% of distributed traces while Development traffic stays low.

Log application events at Information level and above. Suppress routine health checks without hiding failures. Enable Debug or Trace only during investigations. Disable them afterward.

Review volume and sampling before substantial load tests. If volume grows, coordinate sampling at the source across services. Audit retention remains separate. Check actual table retention, SDK and exporter controls, and costs. This decision changed no shared settings.

## Accepted Development response ownership

Under OBS-03 in [ADR-017](decisions/adr-017.md), the project owner handles actionable Development alerts. The owner still needs to select and configure an email address. The owner responds as available during normal development hours. No overnight or 24-hour coverage or response guarantee applies.

Identify the affected service. Link to safe diagnostics and runbooks. Group repeated notifications. Notify the owner on recovery. Reassess support and escalation before the Stage 4 public launch.

OBS-04 below defines initial thresholds. Configuration remains open. This decision sent no emails and configured no alert resources.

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

Exclude expected validation and access denials from unexpected API failures. Review thresholds after observing traffic. Successful processing triggers applicable recovery notices. Investigate DLQ alerts without automatic replay.

Initially show latency, CPU, memory and dependency throttling on dashboards. Base alerts on agreed performance targets and measured behavior of the shared plan. These triggers do not guarantee availability. Evaluation frequency, signal scope, aggregation, recovery windows and implementation remain open.

Authority: [ADR-017](decisions/adr-017.md). These accepted Development triggers supersede earlier proposed generic API/DLQ/outbox wording. Later AI/photo/commercial alerts remain proposals.

## Accepted API latency measurement

PERF-01 in [NFR-002](../requirements/non-functional-requirements.md) sets a target of p95 <=750 ms for standard API reads and writes. Measure reads and writes separately through Azure API Management (APIM) under the agreed representative load. Include normal authorization, Aquarium validation and database commits.

Exclude interactive sign-in, uploads and asynchronous AI and image processing. Report cold starts and dependency failures separately with counts. The target sets no latency alert threshold and does not prove capacity. The load profile, test harness and latency alert settings remain open.
