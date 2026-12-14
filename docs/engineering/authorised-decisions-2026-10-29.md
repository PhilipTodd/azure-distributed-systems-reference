# Authorized decisions — 29 October 2026

**Closeout update, 4 November 2026.** The owner accepted Stage 1 and merged the handover in [PR #47](https://github.com/PhilipTodd/azure-distributed-systems-reference/pull/47). The dated entries below preserve the decisions and status at the time. [Stage 1 completion checklist](stage-1-completion-checklist.md)

## Stage 2 readiness baseline — SPEC-01–04

Status: Accepted by the human owner in this chat.

After reviewing the readiness specification and four recommendations, the owner stated “I accept the above recommendations.”

Accepted scope:

- SPEC-01: the documented exact dependency/image selections and built-in xUnit assertions. Published compatibility constraints apply, including TypeScript 6.0.3 for Angular 22.
- SPEC-02: the documented concrete contract routes/wire names, precision, volume representation/conversion/display rules, payload limits, error conventions and retry/configuration settings.
- SPEC-03: the 12 presented scientific definition variants, reporting bases, units, qualifiers and input bounds as the initial catalog. No generic ppm or automatic cross-basis/dKH conversions.
- SPEC-04 covers Local ports, pinned SQL and Cosmos images, certificate handling, the configuration template and the bootstrap sequence. Check support for the required operations.

Baseline: [Stage 2 readiness specification](stage-2-readiness-specification.md), [schemas](../api/schemas/stage-2.schema.json), [initial seed definitions](../api/schemas/stage-2-seed-proposal.json) and [configuration template](../development/stage-2-configuration.example.json). Existing proposal/candidate filenames remain for link continuity. Their acceptance status is recorded here and in their content.

This closes preparation/review of the presented baseline and initial scientific seed decisions. It does not claim application restore/build, emulator execution, scientific correctness testing, live cloud verification or resource installation. Actual feasibility/compatibility conflicts and changes to accepted contracts/security/scientific meaning require a focused decision.

Application implementation, shared platform changes, deployment, spending, merge and final Stage 1 acceptance require separate authorization.

The next steps at that time were a scoped Shared Platform inventory, authorized provisioning of missing prerequisites, checks and handover. Local setup and baseline delivery evidence remained open. This record did not start that work.
