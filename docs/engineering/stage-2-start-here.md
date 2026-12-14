# Stage 2 agent handoff

The owner accepted Stage 1 foundations on 4 November 2026. Stage 2 covers secure sign-in, tank setup and how owners save and retrieve a measurement panel. Start implementation after the owner authorizes a specific work package.

[Stage 1 closeout](stage-1-completion-checklist.md) · [Stage 2 exit criteria](delivery-plan.md#stage-2--secure-tank-and-measurement-vertical-slice)

## Find the authoritative input

| Question | Source |
| --- | --- |
| What behavior is required? | [Functional requirements](../requirements/functional-requirements.md), [delivery plan](delivery-plan.md), and the relevant [API contract](../api/catalogue.md). |
| What routes, payloads and catalog are accepted? | [SPEC-01–04 and route table](stage-2-readiness-specification.md), [JSON Schema](../api/schemas/stage-2.schema.json), and [scientific seed data](../api/schemas/stage-2-seed-proposal.json). |
| Who owns data, identity and architecture? | [Accepted ADRs](../architecture/decisions/README.md), [service boundaries](../architecture/services.md), and the [authoritative Structurizr model](../architecture/structurizr/workspace.dsl). |
| Which environment and tooling have been verified? | [Local setup](../../local/README.md), [Stage 1 evidence](stage-1-completion-checklist.md), and [Development delivery results](../infrastructure/step-7-delivery-verification.md). |
| What may the agent change? | The owner-approved assignment, [root agent rules](../../AGENTS.md), [engineering standards](standards.md), and [Definition of Done](definition-of-done.md). |

An accepted decision establishes design intent. A verification record establishes what ran in a particular environment. Dated records describe the status at the time. If two authoritative sources disagree, cite both and bring the specific conflict to the owner before implementing that behavior.

For measurement-panel work, start with the [consolidated submission contract](../api/aquarium-validation-contract.md). It brings the accepted behavior together and links the exact schema, identity, persistence and versioning inputs.

## Assign and verify work

1. Start with the [Aquarium profile and tank package](stage-2-profile-tank-work-package.md). Resolve its prerequisites and get approval for its paths and scope.
2. Record the approved package in an issue or use it for a [Spec Kit](https://github.com/github/spec-kit) pilot. Review the scope, plan and tasks before implementation. For Spec Kit, keep feature artifacts at the repository root in the layout for the selected version. Link to the authoritative documents. Base the constitution on existing ownership, isolation, testing and approval rules.
3. Use one implementation assignment and independent review for the first package. After agreement on interfaces and ownership, split work across Aquarium, Tracking and the SPA.
4. Run the applicable foundation checks. For offline checks, use `python -m unittest discover -s tests -p 'test_*.py'`. For Local dependencies, use the documented `up`, `check`, `down` sequence. GitHub builds the verifier with SDK 10.0.403 and locked packages.
5. Report product checks separately. Add build and test entry points with the approved application projects.

[Local commands](../../local/README.md) · [Verifier build workflow](../../.github/workflows/build-stage1-verifiers.yml)

Use `src/services/Aquarium/`, `src/services/Tracking/`, `src/web/` and `tests/` as the proposed assignment boundaries. Confirm the exact product project paths in the first implementation plan. Keep published Jekyll content and its URLs under [`docs/public-jekyll-site/`](../public-jekyll-site/README.md). Keep historical deployment evidence linked from the checklist.
