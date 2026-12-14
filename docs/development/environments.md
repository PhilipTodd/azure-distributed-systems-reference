# Initial environments and shared-platform prerequisite

Version: 0.3 | Date: 20 October 2026 | Status: Accepted environment scope. Implementation details Draft

## Initial environment scope

| Environment | Purpose | Initial status |
| --- | --- | --- |
| Local | Developer execution and repeatable automated tests. Compatible emulators/test doubles and selected authorized development Azure dependencies | Included initially |
| Development (dev) | Deployed integration tests and demonstrations on the shared Azure platform | Included initially |
| Test | Release validation environment to be designed during release preparation | Provisioning deferred |
| Production | Public operation, with release-specific identity/data/security/recovery controls | Provisioning deferred |

Acceptance: owner's explicit agreement to Local and Development only, with Test and Production provisioning deferred until release preparation. See ADR-025. Automated unit/integration/E2E tests still run initially. “Test environment deferred” does not mean testing deferred.

Use synthetic development data and development identities separate from eventual production. Local code may access approved dev dependencies where emulation is unsuitable. This is not a separate local Azure environment or permission to use production resources.

Exact versions, emulator feature coverage, runtime settings, network topology, deployment credentials and dev identities remain detailed decisions. No Test/Production resources, parameter files or deployment jobs are required merely to complete Stage 1.

## External platform prerequisite

The owner will request changes to azure-reference-platform and its Bicep deployment outside the Parameter Pilot application process. Before agents start implementation, provision and check the shared development resources.

Platform infrastructure includes intended shared APIM, ACR, Blob Storage account and PostgreSQL Flexible Server, alongside existing shared SQL/Cosmos/Service Bus/compute/monitoring. This is an agreed target, not blanket provisioning authority. PP-exclusive App Configuration stores and Key Vaults are PP-owned under ADR-031, deployed when PP Bicep is altered. They are not prerequisites that the shared-platform repository must provision.

Parameter Pilot references existing hosting and manages only approved application resources/content: API definitions/policies, images, PP-exclusive configuration/vault instances and their scoped content/grants (when PP Bicep is altered), photo containers/lifecycle and Advisor database/schema/tables/embeddings. Shared PostgreSQL server/capacity/extensions/backups belong to the platform. Advisor owns its database and data.

Do not use naming prefixes or App Configuration labels as security boundaries. Check enforceable isolation. Use separate instances if the chosen shared arrangement cannot meet access requirements.

## Stage 1 readiness evidence

Before implementation, get platform deployment revision/resource IDs, endpoint/configuration references, approved child-resource management scopes, data-plane roles and sufficient capacity. Check shared-plan compatibility/Always On, runtime access and local setup. Record how secrets are supplied without committing values.

The platform handover and verification are dependencies, not tasks authorizing Parameter Pilot agents to modify or deploy the platform. APIs/workers/AI/photo features still arrive in their delivery stages. Platform readiness does not require unused application workloads to be deployed.

## Release preparation

Before the first public release, explicitly decide Test/Production provisioning, physical/logical isolation, costs, identity/data separation, access, deployment/promotion approvals and recovery. Production suitability is not inferred from successful dev demonstrations.

## Accepted Development hosting and configuration

ADR-011/026/027 specify separate API apps on a shared plan. Narrow public backend restrictions behind APIM depend on address checks. Initial hosting excludes Front Door and WAF. Managed identities control access to App Configuration and Key Vault.

Commit only nonsecret Local defaults. Keep Local secrets in User Secrets or equivalent untracked settings. The owner accepted individual developer identities and operational policies. Grants, startup, retries and provider details remain open. These documents create no cloud resources.

## Accepted hybrid/developer baseline

ADR-029 combines practical local stores, emulators and deterministic test doubles with approved Development dependencies in Azure. Test cloud features in Azure. Developers use individual Entra identities/approved logins and scoped dev grants, distinct from customer sign-in. No copied deployed credentials/shared account. See [Local specification](local-development.md) and [technology baseline](../engineering/technology-baseline.md).

Configuration high-level refresh/rotation/failure policies are now accepted ADR-027. Exact roles/bootstrap/retry/provider settings remain open.
