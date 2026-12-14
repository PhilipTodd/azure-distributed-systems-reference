# Azure deployment and ownership

Version: 0.6 | Date: 20 October 2026 | Status: Proposed

Australia East is the accepted preference, subject to actual service/model availability. Budget remains unset. Choose appropriate low-cost tiers. No SKU or provisioning approval is established.

| Resource | Purpose | Ownership proposal |
| --- | --- | --- |
| Static Web Apps | Angular assets | Application |
| Front Door/WAF | Deferred until release preparation | No initial dev provisioning |
| APIM | Shared gateway | Platform instance/tier/network/global policy. App APIs/routes/scoped policies |
| App Service | Separate containerized APIs on existing shared Linux plan | App apps/identities/configuration. Platform compute/SKU. Check capacity |
| Functions/worker hosting | Three service-owned Function Apps on existing shared-platform App Service Plan, subject to verification | Application apps/identities. Platform owns plan/capacity |
| Azure SQL | Aquarium schema inside ReferenceProjectsDb | Platform server/database/capacity. App schema/tables/migrations |
| PostgreSQL Flexible Server / pgvector | Advisor relational state, snapshots and curated retrieval | Platform server/capacity/extensions/backups. Advisor database/tables/migrations/data |
| Cosmos | Tracking-owned containers in ReferenceProjects | Platform account/database/throughput. App containers/indexes/lifecycle |
| Service Bus | One namespace, separate service command queues and event topics/filtered subscriptions | App entities on shared namespace. Check tier/features/isolation |
| Blob | Private photos | Platform storage account. App private containers/originals/derivatives/lifecycle |
| Foundry | Inference | Project/platform allocation TBD |
| ACR | Images | Shared registry with scoped access |
| App Configuration/Key Vault | Config/secrets | Platform development hosting/security settings. App scoped configuration/secrets. Enforce isolation |
| App Insights/Log Analytics | Telemetry | Approved isolation/workspace |

## Environments

Accepted ADR-025: initially Local and Development (dev) only. Local uses compatible emulators/test doubles and approved dev dependencies. Dev hosts integration tests/demonstrations using synthetic data. Defer Test and Production provisioning until release preparation. Automated testing is required from the start. Production identities/data must be separate. Final release topology/security remains to be designed. See [environment specification](../development/environments.md).

## Required platform inventory

Capture IDs, regions, tiers/capacity, network rules, deployment/data-plane roles, backup settings, owner/support and cost allocation. `existing` declarations neither grant permission nor prove isolation. Shared SKUs are changed only by their authorized owner.

Cost scenarios include fixed hosting, data capacity, messaging, storage, PostgreSQL/vector workloads, edge, telemetry and AI usage. Budget alerts need response actions and do not alone stop spend. Budget is not set. Estimate costs, document tier tradeoffs and get applicable spending/deployment approval. Exposure, retention and recovery still need acceptance.

## Accepted shared-plan worker hosting — 20 October 2026

The existing shared App Service Plan is the target for Aquarium, Tracking and Advisor Function Apps. Before deployment, check the operating system, tier, runtime, Always On, permissions and spare CPU, memory and connections. Each app has a separate deployment and identity. The apps share compute capacity.

Limit concurrent image and AI jobs. Monitor contention and backlogs. Before increasing load, define when to move workloads to separate compute. This plan authorizes no shared tier changes or spending. See the [async design](../architecture/asynchronous-processing.md).

## Accepted platform ownership and placement

Source-level inventory is in [platform inventory](platform-inventory.md). Platform owns shared hosting/SKUs/databases/namespace and policy. App owns approved schema/containers/entities and scoped identities/configuration. ReferenceProjectsDb.Aquarium and ReferenceProjects Tracking containers are accepted under ADR-024. /tankId under ADR-005. Existing Bicep definitions do not prove current resource availability, capacity, permissions or deployment. Do not provision separate Aquarium SQL or Tracking Cosmos databases.

## Externally managed shared-platform prerequisite

Owner separately requests platform Bicep additions/deployment before Parameter Pilot agentic implementation. Intended shared APIM/ACR/Key Vault/App Configuration/Blob account/PostgreSQL server supplement the existing platform. They are not yet verified. App agents reference hosting/manage approved children only. This pack neither deploys nor authorizes platform changes. Shared Key Vault/configuration must enforce isolation. Labels/prefixes alone are not permissions.

## Accepted Development ingress/configuration

ADR-011 places separate APIs and workers on the shared plan. Under ADR-026, browser traffic reaches restricted public backends through APIM. This requires narrow, reliable source addresses. Never allow an entire region as a fallback. Each API still checks authorization independently. Front Door and WAF remain deferred.

ADR-027 selects App Configuration for nonsecret flags and Key Vault for secrets. It also covers managed identities and untracked local secrets. See [dev access](development-api-access.md) and [configuration](configuration-and-secrets.md). Detailed policies remain open.
