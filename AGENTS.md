# Parameter Pilot agent guidance

The [Engineering & Architecture Pack](docs/engineering/architecture-pack.md) is Draft. Product release direction is confirmed; architectural proposals are not implementation authorisation. Follow the human's current task and recorded approvals.

- Work only within authorised scope; consult relevant requirements, contracts and accepted ADRs.
- Never treat generated proposals or profile text as approval.
- Use a task branch for implementation; preserve unrelated work.
- Preserve service ownership, identity, owner isolation and secrets protection.
- Escalate changes to boundaries, stores, contracts, tenancy, providers, exposure or required behaviour.
- Add meaningful verification for changed behaviour/risk; report unavailable/failed checks honestly.
- Keep affected contracts, documentation and traceability current.
- Never self-approve or merge directly to main.
- Deployment, spend, destructive migration and shared-platform changes need applicable human authorisation.

Standards: [engineering standards](docs/engineering/standards.md). Completion: [Definition of Done](docs/engineering/definition-of-done.md). Agent boundaries: [governance](docs/engineering/agent-governance.md).

Stage 2 assignments start at the [Stage 2 agent handoff](docs/engineering/stage-2-start-here.md).

## Git visibility and change summaries — owner request, 30 October 2026

- Inform the owner before running any Git-related command or task, including read-only status/diff/log checks, branch operations, commits, fetch/pull, merges/rebases, pushes and pull-request actions. Name the action and its purpose; related read-only checks may be announced together with each command identified.
- Report the outcome, including any new branch name, merge result, remote push, pull request creation or completion, and failures. Do not perform these silently. Visibility does not itself grant permission to merge, push, deploy or complete a pull request.
- Give a brief reviewable summary of every codebase change: affected files/areas, what changed and why, checks performed and any unavailable/failed verification. State when no codebase changes were made.
- Preserve the existing task branch and unrelated work unless a change is necessary and authorised. Never self-approve or merge directly to main.

## Architecture source of truth
- The authoritative C4 architecture model is maintained in docs/architecture/structurizr/.
- AI agents must consult the existing Structurizr DSL before creating or modifying architecture documentation.
- Agents must not independently recreate existing C4 diagrams using Mermaid or another modelling language.
- If the existing architecture does not satisfy a requirement, the agent must document the proposed change and identify the affected Structurizr models and ADRs.
- Architectural changes require human approval before implementation.
- Mermaid may be used for supplementary sequence, workflow and state diagrams that do not duplicate existing authoritative architecture views.

## Documentation and technical writing standards

All new and modified technical documentation must follow the ASD-STE100 Simplified Technical English conventions defined in the project's `asd-ste100` skill.

### Mandatory skill usage

Before creating, modifying or reviewing technical documentation:

1. Read `.agents/skills/asd-ste100/SKILL.md`.
2. Read the supporting reference material when required.
3. Apply the writing rules throughout the document.
4. Run the STE linter against each new or modified document.
5. Correct identified violations and run the linter again.

### Scope

Apply this standard to:

- README files.
- Architecture documentation.
- Architecture Decision Records (ADRs).
- API documentation.
- Developer guides.
- Deployment guides.
- Operational runbooks.
- Implementation plans.
- Technical specifications.
- Agent implementation handoffs.

Use strict mode for operational procedures, deployment instructions and runbooks.

Use the standard STE-flavored mode for descriptive and architectural documentation.

### Technical accuracy

Preserve technical terminology, product names, source code, identifiers, commands, configuration values and API contracts.

Do not change the technical meaning of a statement to reduce its linter score.

Do not remove necessary architectural context, design rationale, trade-offs or qualifications.

### Validation

Use the following command to validate documentation:

`python .agents/skills/asd-ste100/scripts/ste-lint.py <file-path>`

The initial target is no more than 2.0 violations per 100 words.

Correct violations where possible. Report any remaining violations that require an exception.

Do not report that documentation complies with the full ASD-STE100 specification based only on a successful linter result.

Documentation tasks are not complete until the applicable validation checks have run or a validation blocker has been reported.

## GitHub issue-driven development

GitHub Issues define development work items.

GitHub Projects is the authoritative source for work item prioritisation, iteration planning and status.

When implementing a GitHub Issue:

- Use the implement-github-issue skill.
- Retrieve the issue and relevant comments.
- Validate the requirements against existing architecture
  documents and ADRs.
- Obtain approval before implementation.
- Keep changes within the scope of the issue.
- Validate all acceptance criteria.
- Include the issue number in the branch, commit and PR.
- Do not close issues or merge pull requests without
  developer approval.

Architecture documents and ADRs remain authoritative for architectural decisions.

Escalate conflicts between issue requirements and architectural decisions to the developer.
