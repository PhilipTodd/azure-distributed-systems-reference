# Configuration and vault isolation verification

Date: 3 November 2026 | Status: Authoritative Stage 1 step 2 verified

## Actual identity results

[Evidence](evidence/configuration-vault-access-2026-11-03.json) records 30 passing checks from the existing closed hosts using only ManagedIdentityCredential(SystemAssigned). Each token object ID matched the expected Aquarium or Tracking managed identity. The tests used owner CLI credentials only for setup, metadata inspection and cleanup. Runtime access tests used the workload identities alone.

| Per-host check | Result |
| --- | --- |
| Own App Configuration key read | Allowed. Known synthetic value matched |
| Cross-service configuration read | Denied |
| Configuration create/update/delete | Denied |
| Own disposable secret read | Allowed. Expected SHA-256 hash matched without logging the value |
| Cross-service secret read | Denied |
| Secret create/update/delete | Denied |
| Role-assignment administration write on own store/vault | Denied. Attempted to PUT existing read-role assignments with unchanged properties |
| Resource-management write on own store/vault | Denied. Attempted to PATCH existing tags unchanged |
| Explicit system identity/object ID | Matched expected host identity |

Listing metadata does not grant administration rights. The first probe expected the service to deny metadata requests. The final checks used idempotent write attempts instead. All writes returned Forbidden. No test required broader runtime permissions. Any unexpected HTTP status still counts as a failure.

## Setup and cleanup scope

The owner authorized this run in the [3 November decisions](../engineering/authorised-decisions-2026-11-03.md). Temporary access included two host pulls and one owner publisher, each limited to the repository. Four owner assignments allowed content setup at individual PP stores and vaults. Two Key Vault Reader assignments allowed metadata checks after setup access ended. These checks confirmed asynchronous deletion.

Cleanup removed all nine assignments and confirmed their absence. Each runtime retained only App Configuration Data Reader on its store and Key Vault Secrets User on its vault.

The test created only a nonce-prefixed Stage1:Step2 configuration key and a pp-step2 secret in each service resource. It checked a separate target for denied creation in the same synthetic namespace and cleaned it if necessary. Random secret values stayed in memory. The private image used expected hashes internally. Evidence excludes those hashes. The test inspected no real settings, secret values or credentials.

Configuration keys and active test secrets are absent after cleanup. Two disposable secrets remain soft-deleted, with metadata showing their deletion and scheduled purge under existing retention/purge protection. The test attempted no purge.

Secret deletion is asynchronous. Cleanup now waits for deletion metadata before removing owner setup access and retains that access for retry if cleanup fails. The final check used metadata-only deleted-secret listing, which does not return secret values.

Both API hosts returned to enabled=false/publicNetworkAccess=Disabled, main and SCM default Deny, original empty image configuration, original Always On/selected settings and original logging state. Logging retained this run’s original three-day/35 MB disabled setting. The earlier unset-to-three-day normalization belongs to step 1 and was not introduced again here.

Stores remain Free/key-auth-disabled. Vaults retain RBAC, purge protection and 90-day soft delete. Resource tags and permanent read grants are unchanged. This mode changed no SQL password, database, Cosmos data or shared plan setting.

## Reproduction and evidence

Source: [probe](../../tests/Stage1.AccessProbe/README.md), [coordinator](../../scripts/run-workload-access-verification.py). Build/publish the probe, then use the explicitly authorized configuration mode:

```powershell
dotnet restore tests/Stage1.AccessProbe/Stage1.AccessProbe.csproj --locked-mode
dotnet publish tests/Stage1.AccessProbe/Stage1.AccessProbe.csproj -c Release --no-restore --no-self-contained -o tests/Stage1.AccessProbe/.runtime/publish
python scripts/run-workload-access-verification.py --phase all --mode configuration
```

The ignored journal records exact restoration and temporary-assignment IDs before changes. --phase cleanup can be retried and is idempotent after completion. Management-plane log retrieval keeps ingress blocked and filters stale results by run/role/attempt timestamp. A private image by immutable digest is retained as a reproducible artifact. Temporary Docker authentication is removed. No Git publication or merge occurred during this work.

This verifies access controls, not application configuration-provider loading, secret rotation/refresh or outage behavior. Those behaviors remain implementation work. Step 3 covers controlled migration/developer/deployment permissions. The [authoritative checklist](../engineering/stage-1-completion-checklist.md) governs the remaining scope.

References: [App Configuration Entra data-plane permissions](https://learn.microsoft.com/en-us/azure/azure-app-configuration/rest-api-authorization-azure-ad), [Key Vault RBAC](https://learn.microsoft.com/en-us/azure/key-vault/general/rbac-guide), [deleted-secret metadata listing](https://learn.microsoft.com/en-us/rest/api/keyvault/secrets/get-deleted-secrets/get-deleted-secrets).
