# Stage 2 agent handoff

Stage 1 foundations were accepted on 4 November 2026. Stage 2 covers the secure owner journey from sign-in and tank setup to saving and retrieving a measurement panel. Begin implementation after the owner authorises a specific work package. [Stage 1 closeout](stage-1-completion-checklist.md) · [Stage 2 exit criteria](delivery-plan.md#stage-2--secure-tank-and-measurement-vertical-slice)

## Find the authoritative input

| Question | Source |
| --- | --- |
| What behaviour is required? | [Functional requirements](../requirements/functional-requirements.md), [delivery plan](delivery-plan.md), and the relevant [API contract](../api/catalogue.md). |
| What routes, payloads and catalogue are accepted? | [SPEC-01–04 and route table](stage-2-readiness-specification.md), [JSON Schema](../api/schemas/stage-2.schema.json), and [scientific seed data](../api/schemas/stage-2-seed-proposal.json). |
| Who owns data, identity and architecture? | [Accepted ADRs](../architecture/decisions/README.md), [service boundaries](../architecture/services.md), and the [authoritative Structurizr model](../architecture/structurizr/workspace.dsl). |
| Which environment and tooling have been verified? | [Local setup](../../local/README.md), [Stage 1 evidence](stage-1-completion-checklist.md), and [Development delivery results](../infrastructure/step-7-delivery-verification.md). |
| What may the agent change? | The owner-approved assignment, [root agent rules](../../AGENTS.md), [engineering standards](standards.md), and [Definition of Done](definition-of-done.md). |

An accepted decision establishes design intent. A verification record establishes what ran in a particular environment. Dated records describe the status at the time. If two authoritative sources disagree, cite both and bring the specific conflict to the owner before implementing that behaviour.

For measurement-panel work, start with the [consolidated submission contract](../api/aquarium-validation-contract.md). It brings the accepted behaviour together and links the exact schema, identity, persistence and versioning inputs.

## Assign and verify work

1. Start with the [Aquarium profile and tank package](stage-2-profile-tank-work-package.md). Resolve its prerequisites and obtain approval for its paths and scope.
2. Put the approved package into an issue, or use it as input to a Spec Kit pilot. Review scope, plan and task list before implementation. If using Spec Kit, keep feature artefacts at the repository root in the selected version's layout and link to the canonical docs. Base its constitution on existing ownership, isolation, testing and approval rules. [Spec Kit](https://github.com/github/spec-kit)
3. Use one implementation assignment and independent review for the first package. Split work by Aquarium, Tracking and the SPA after interfaces and ownership are agreed.
4. Run the applicable foundation checks and report product checks separately. Use `python -m unittest discover -s tests -p 'test_*.py'` for the existing offline checks and the documented `up`, `check`, `down` sequence for Local dependencies. GitHub's verifier build uses SDK 10.0.403 and locked packages. Add actual product build and test entry points with the approved application projects. [Local commands](../../local/README.md) · [Verifier build workflow](../../.github/workflows/build-stage1-verifiers.yml)

Use `src/services/Aquarium/`, `src/services/Tracking/`, `src/web/` and `tests/` as the proposed assignment boundaries. Confirm the exact product project paths in the first implementation plan. Keep published Jekyll content and its URLs under [`docs/public-jekyll-site/`](../public-jekyll-site/README.md). Keep historical deployment evidence linked from the checklist.
