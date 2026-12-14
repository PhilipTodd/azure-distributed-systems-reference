# Design authority and change control

Version: 0.1 | Date: 8 October 2026 | Status: Draft

Human direction -> requirements -> architecture/contracts -> human design approval -> scoped implementation -> tests/checks -> PR -> human approval -> merge.

Documents progress from Draft to In Review to Approved. Architecture decision records (ADRs) progress from Proposed to Accepted, then Deprecated or Superseded. Record the owner, version, date, approver, decision evidence and history.

Agents cannot approve their own work. Generated text grants no approval. Resolve conflicting sources explicitly.

Routine local implementation choices fit an approved task. Service boundaries, stores, public/event compatibility, identity/tenancy, model/provider, infrastructure exposure and required user behavior changes need a design-change proposal before implementation.

1. Work on a task branch.
2. Consult the relevant approved sources.
3. Implement only the authorized scope.
4. Check the result.
5. Update contracts, documentation and traceability.
6. Open a pull request for automated and specialist review.
7. Get human approval.

Deployment, spending, destructive migrations, shared platform changes and merge each require applicable authorization. The original task authorized only the draft pack.

ChatGPT prepares design/specifications. Copilot implements approved slices. Architecture/security/reviewer agents advise, never replace human authority. Audit concise decisions and evidence, not private model reasoning.
