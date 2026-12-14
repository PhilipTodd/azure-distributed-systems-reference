# Evidence register

Version: 0.4 | Date: 20 October 2026 | Status: Draft

## Status vocabulary

| Status | Meaning |
| --- | --- |
| Confirmed intent | Owner direction carried forward from the handover or current chat |
| Observed | File content inspected, not proof of deployment or behavior |
| Proposed | Recommendation awaiting human approval |
| TBD | Missing or unresolved information |

## Sources

Primary handover: `C:\AI-Context\context-azure-distributed-systems-reference\Parameter-Pilot-Engineering-Architecture-Pack-Handoff.md`, prepared 7 October 2026. It cites the earlier “Choose Parameter Pilot” conversation. That conversation was not independently retrieved for this pack.

The review inspected the current checkout directly. It did not depend on the handover's selective Repomix snapshot or change that snapshot.

| Evidence | Observation | Limit |
| --- | --- | --- |
| `ParameterPilot.slnx` | Folder entries and legacy OrderService name. No project entries | No functioning application solution established |
| `src/web/coming-soon` | Static page and image | Not the proposed Angular application |
| `docs/architecture/structurizr` | Parameter Pilot candidates for three services and a generic event processor | Not accepted service boundaries |
| `infra/bicep/environments/dev/main.bicep` | Resource group and Static Web App module | No broader platform wiring established |
| `infra/pipelines` | Azure DevOps deployment YAML | Conflicts with intended GitHub Actions delivery authority |
| `docs/azure.md` | Claims shared-resource wiring and broad application resources | Claims exceed inspected Bicep |
| `README.md` | Legacy reference-project branding | Must be reconciled deliberately |
| Jekyll configuration and documentation | Existing presentation system | Preserve until a presentation change is approved |

## Reconciliation backlog (initial 8 October inventory, see update below)

- Add explicit Foundry inference dependency to Structurizr.
- Replace unrestricted cross-service store access with owner APIs or approved projections.
- Replace generic event-processor ownership with service-owned worker roles.
- Rename “Parameter Event Store” to Tracking History Store. The proposal excludes full event sourcing.
- Replace ambiguous PhotoUploaded/PhotoAdded terminology with distinct upload/processing states.
- Model SPA token acquisition separately from gateway validation.
- Reconcile legacy OrderService and project branding.
- Correct infrastructure documentation when modules actually exist.
- Select one CI/CD authority before migrating deployment pipelines.

The review covered no live Azure resources, permissions, domain ownership, budgets or running services. This pack reports no application build or test results.

## Model update — 19 October 2026

The initial observations describe evidence before the update. The owner selected PostgreSQL with pgvector, uploads through Tracking and photo derivatives from the worker. The authoritative DSL reflects those changes and Advice history. See [current C4 reconciliation](../architecture/c4.md) and the [approval record](authorised-decisions-2026-10-19.md).

The update removed duplicate Mermaid C4 views. At that point, workspace.json and SVGs still needed regeneration. Other model gaps remained open. The review included no live Azure checks or deployment.

## Platform repository evidence — 20 October 2026

Inspected C:\Git\azure-reference-platform documentation/main Bicep/modules/dev parameters read-only. Observed shared ReferenceProjectsDb and ReferenceProjects definitions. Accepted app use is Aquarium schema and Tracking-owned /tankId containers. See [inventory](../infrastructure/platform-inventory.md). Source observations supersede “inventory unavailable” for repository definitions only. No live Azure resources/permissions/cost verification performed.

## CI/CD decision update

The Azure DevOps files remain in infra/pipelines. ADR-018 selects GitHub Actions as the sole target authority and requires checks before migration and retirement. This resolves the decision gap. The documentation change did not migrate, disable, remove or run any live workflows.
