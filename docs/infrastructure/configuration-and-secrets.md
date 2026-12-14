# Configuration and secrets

Version: 0.4 | Date: 30 October 2026 | Status: Accepted PP-exclusive ownership/isolation. Deployment deferred to PP Bicep

| Information | Accepted location |
| --- | --- |
| Deployed nonsecret settings / feature flags | PP-owned service-isolated Azure App Configuration |
| Unavoidable secrets | PP-owned service-isolated Key Vault |
| Secret pointers | Key Vault references where supported. No secret value in App Configuration |
| Local nonsecret defaults | Version-controlled configuration |
| Local dev secrets | .NET User Secrets or equivalent untracked local settings |
| Browser configuration | Public/nonsecret values only |

Managed identities are the preferred deployed access mechanism. Each API/worker receives only the required content access. Local User Secrets is unencrypted. Protect developer accounts/machines and never use it as production vault hosting.

PP owns lifecycle/Bicep/security and scoped content/approved assignments for its exclusive instances (accepted ADR-031). Provision them when PP Bicep is altered. No platform-owned instance is required for this slice. Check actual enforceable separation. Labels/prefixes do not restrict access. The accepted PP-owned service instances still require actual isolation tests. Any wider topology change requires the applicable owner approval.

Still decide naming, concrete RBAC/developer grants, bootstrap/precedence, retry/timeouts, secret version selection/provider rotation details and audit implementation. Startup/restart refresh, operator-controlled rotation and required-configuration failure policy are accepted below. No numeric periods or actual credentials are set here.

Acceptance tests: allowed access succeeds. Cross-app access denied. No source/browser/log/image artifact secret leakage. Setup reproducible. Later refresh/rotation/failure policies demonstrable.

See accepted [ADR-027](../architecture/decisions/adr-027.md), [environment scope](../development/environments.md) and [security](../architecture/security.md).

[Key Vault references](https://learn.microsoft.com/azure/azure-app-configuration/use-key-vault-references-dotnet-core), [local secrets](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets?view=aspnetcore-10.0), [App Service access restrictions](https://learn.microsoft.com/en-us/azure/app-service/overview-access-restrictions).

## Accepted service access matrix

| Identity | Permitted access | Not implied |
| --- | --- | --- |
| Aquarium API and Aquarium worker, each independently scoped | Required Aquarium settings and Aquarium secrets | Tracking/Advisor secrets or configuration administration |
| Tracking API and Tracking worker, each independently scoped | Required Tracking settings and Tracking secrets | Aquarium/Advisor secrets or configuration administration |
| Advisor API and Advisor worker, each independently scoped | Required Advisor settings and Advisor secrets | Aquarium/Tracking secrets or configuration administration |
| Application deployment identity | Approved configuration-management rights, separate from runtime grants | Blanket secret reads/administration, other-project or platform-wide rights |

Each API/worker keeps its own managed identity and only necessary grants, even within one service. Explicitly approved nonsecret settings may be shared. Cross-service secret access is not automatic.

### Enforcement and readiness

Check shared App Configuration/Key Vault support the exact intended boundaries using enforceable access controls. Names, key prefixes and labels merely organise data. If isolation cannot be enforced, propose separate stores/vaults for approval. Do not broaden service access silently or provision replacements automatically.

Test required reads, denied cross-service reads, approved shared nonsecret access, denied runtime administration and bounded deployment management. Record evidence before Stage 1 access readiness is closed.

### Remaining decisions

Select actual roles/scopes, developer access, sharing rules and concrete implementation. High-level refresh/rotation/failure policies are now accepted below. Exact implementation settings remain TBD. Service-level isolation is accepted. These unresolved settings do not revoke that acceptance. See ADR-027 for approval evidence.

## Accepted operational policy

| Situation | Accepted behavior |
| --- | --- |
| Startup/config change | Load at startup. Controlled restart/redeploy applies ordinary changes in initial dev |
| Feature flags | Dynamic refresh deferred until specific need |
| Running jobs | Keep starting configuration. Interrupted work retries/resumes under idempotent job design |
| Secret rotation | Operator controlled. Use provider-supported overlap, Key Vault update, affected-app restart and verification before old-secret revocation |
| No credential overlap | Coordinated maintenance. Do not assume zero interruption |
| Suspected exposure | Prompt rotation/revocation handling |
| Key Vault update | Not proof of live connection renewal. Check actual downstream use |
| Missing/invalid required startup config/secret | Not Ready. No request/job processing. Safe diagnostics, bounded retries |
| Configuration-store outage while running | Continue loaded settings only if required authorization/downstream access still valid |
| Required credentials/authorization fail | No insecure fallback. Fail protected operation. Recoverable job remains retryable, never false success |
| Local dev Azure identity | Individual Entra login with approved dev permissions. No shared account/copied workload identity |

Detailed retry limits, restart draining/resumption, actual role scopes, provider credential lifetimes/version selection and renewal/revocation mechanics remain open. No automatic scheduled rotation or continuous configuration refresh is introduced. See ADR-027/029 for authority.

## Effective service isolation verified — 3 November 2026

Stage 1 step 2 passed 30 managed identity checks across Aquarium and Tracking stores and vaults. Required synthetic reads succeeded. Access controls denied create, update, delete, cross-service reads and administration writes. Permanent runtime read roles stayed unchanged.

Cleanup removed synthetic keys, active secrets and temporary grants. Existing retention rules keep two disposable secrets after soft deletion. No purge occurred. Both hosts returned to their original settings with access closed.

See the [verification runbook](configuration-vault-access.md) and [evidence](evidence/configuration-vault-access-2026-11-03.json). Earlier statements about pending isolation checks describe the previous status. These tests do not establish application refresh, rotation or failure handling.
