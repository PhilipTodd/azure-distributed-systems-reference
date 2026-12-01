# Parameter Pilot repository context

Stage 1 foundations are complete. Start Stage 2 assignments from the [agent handoff](../docs/engineering/stage-2-start-here.md) and the owner-approved work package. Follow [AGENTS.md](../AGENTS.md) for scope, Git visibility and approval rules.

Use requirements and contracts for behaviour, schemas for payload shape, accepted ADRs for decisions and Structurizr for the C4 model. Check [service boundaries](../docs/architecture/services.md), [security](../docs/architecture/security.md), and the applicable contracts before editing. Aquarium owns profile and tank authority and its SQL schema. Tracking owns its Cosmos container and partitioned measurement writes. Keep service data access scoped and keep credentials and customer tokens out of source and logs.

Use the [accepted Stage 2 baseline](../docs/engineering/stage-2-readiness-specification.md), [engineering standards](../docs/engineering/standards.md), and [Definition of Done](../docs/engineering/definition-of-done.md). Prefer the documented Local dependencies and synthetic fixtures. The existing Stage 1 verifier builds and tests cover foundation checks. Add product build and test commands with the authorised application projects.

GitHub Actions is the Parameter Pilot delivery authority. The Stage 1 closeout records the protected checks and legacy queue cutover. Deployment, shared-platform changes and merge follow the existing owner approval gates. [Stage 1 completion](../docs/engineering/stage-1-completion-checklist.md)
