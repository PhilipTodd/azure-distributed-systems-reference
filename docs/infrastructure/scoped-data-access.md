# Aquarium SQL and Tracking Cosmos access

Date: 2 November 2026 | Status: Actual SQL/Cosmos workload verification passed on 3 November. Later permission/delivery work tracked separately

## Scope and deployed results

The [2 November decisions](../engineering/authorised-decisions-2026-11-02.md) record owner authorization. Work used codex/pp-scoped-data-access from the existing readiness commit. This preserved the PR under owner review. At this point, the new branch had no additional commit or push.

| Identity | SQL | Cosmos |
| --- | --- | --- |
| Aquarium API e43e0132-e184-4669-8431-9f5a3ea5393e | Contained EXTERNAL_USER api-adt-aquarium-dev. CONNECT and AquariumRuntime membership only. Production object grants empty | No data assignment |
| Tracking API 6c046dfa-2416-4706-893d-7cc000afecf0 | No runtime user introduced | One custom data role, scoped to ReferenceProjects/parameterpilot-tracking |

## SQL security bootstrap

[001-bootstrap-aquarium-access.sql](../../infra/sql/001-bootstrap-aquarium-access.sql) creates the Aquarium schema. The isolated AquariumSchemaOwner role owns it. Runtime accounts and the shared dbo principal cannot own it under this design. The script rejects mismatched ownership or identity without reassignment.

AquariumRuntime excludes DDL and administration of users, roles and schemas. AquariumMigrations has schema ALTER and limited rights to create objects. It initially has no members. AquariumSchemaOwner has no runtime members.

The owner CLI session resolves the client ID from the deployed managed identity object. The contained user uses that verified client/application ID as its SID with TYPE=E. The SQL server needs no additional directory read grants. A real login test on 3 November exposed the incorrect object ID mapping from 2 November. The repair corrected that mapping.

The runner gets an individual Entra SQL token in memory. It checks the tenant and subscription and resolves the deployed Aquarium principal before acting. It never copies workload credentials or prints tokens.

There are no domain tables yet. The bootstrap grants no schema-wide SELECT/INSERT/UPDATE/DELETE or built-in db_owner/db_datareader/db_datawriter membership. Reviewed migrations must add object-level CRUD grants only on runtime tables. Keep EF migration history excluded. This bootstrap does not create an EF history table or grant runtime access to one.

```powershell
python -m pip install -r scripts/access-requirements.txt
# Default: read-only inspection.
python scripts/bootstrap-aquarium-access.py
# Explicitly authorised apply and transactional permission verification.
python scripts/bootstrap-aquarium-access.py --apply --verify --evidence docs/infrastructure/evidence/aquarium-sql-access-2026-11-02.json
```

Use Azure CLI as the authorized SQL administrator. Use ODBC Driver 18 with certificate validation. The script targets only the Development tenant, subscription, server, database and approved API host. Do not run it as an ordinary developer. Never treat the administrator token as the runtime identity.

Two bootstrap runs produced the same final security state. The test used EXECUTE AS for synthetic object-level CRUD as the contained user. SQL denied schema, role and user administration, database CONTROL, DDL and migration probe reads and writes. It also denied zero-row reads on existing BlastPlanning and Ticketing tables. The test read no customer rows.

The test created all synthetic tables and temporary object grants in one transaction and rolled it back. No Aquarium objects or runtime object grants persisted. See [SQL evidence](evidence/aquarium-sql-access-2026-11-02.json).

EXECUTE AS checks SQL permissions. It cannot prove App Service token authentication. At this stage, managed identity login and final table grants still needed tests. The bootstrap created no migration principal or CI identity and granted neither the migration role.

## Tracking container and custom role

[cosmos-container.bicep](../../infra/bicep/modules/cosmos-container.bicep) creates three application resources in the existing shared Cosmos account. These are parameterpilot-tracking in ReferenceProjects, a custom role definition and one role assignment. The container uses /tankId Hash v2. The template specifies neither TTL nor dedicated throughput.

Default indexing supplies a starting point only. It implies no approval for application indexes or performance. Keep state, idempotency and outbox records in the same container and logical partition.

The custom role allows exactly readMetadata, items/create/read/replace/upsert/delete, executeQuery and readChangeFeed. It excludes wildcards, stored procedures, conflict management, management operations and throughput permissions.

The account sets the maximum assignable scope. Only the Tracking identity receives the role, and only for the specified container. The role definition alone grants no account-wide access.

The new main parameters deployTrackingDataAccess=false and trackingContainerName/PrincipalId contain no secrets. If the host changes, check the live principal again. The approved deployment set only deployTrackingDataAccess=true. It kept deployServiceFoundations=false to skip stopped hosts and stores. The only entry point remains infra/bicep/environments/dev/main.bicep.

Deployment pp-tracking-access-20261102-b31e7904 Succeeded. Readback verified exact assignment scope/action list, /tankId, no TTL, unchanged BlastIQ resource definition and unchanged shared 400 RU/s. The check accessed no Cosmos domain records. [Cosmos evidence](evidence/tracking-cosmos-access-2026-11-02.json).

```powershell
az bicep build --file infra/bicep/environments/dev/main.bicep --outfile "$env:TEMP/pp-access-main.json"
az bicep build-params --file infra/bicep/environments/dev/main.dev.bicepparam --outfile "$env:TEMP/pp-access-parameters.json"
python scripts/verify-service-foundations.py "$env:TEMP/pp-access-main.json" "$env:TEMP/pp-access-parameters.json"
python scripts/verify-data-access.py "$env:TEMP/pp-access-main.json" "$env:TEMP/pp-access-parameters.json"
```

The tests reject five unsafe mutations. These cover the wrong partition, dedicated throughput, TTL, account-wide grants and wildcard data actions. GitHub validation includes both compiled-template verifiers. This work changed no shared platform repository files.

## Remaining completion gates

- Actual managed-identity SQL login and Cosmos SDK reads/writes/query/transactional batch, including explicit other-product/container/administration denials.
- Concrete Aquarium application migrations/tables, explicit per-object runtime grants and separate controlled migration principal/delivery path.
- Reproducible permission tests under actual workload execution: the hosts currently remain disabled without application images. Do not start or expose them, impersonate them through copied credentials or add temporary broad roles merely to pass tests.
- Ordinary developer access, deployment/registry rights and configuration/vault effective tests belong to the remaining Stage 1 work.

This work progresses step 1. It does not close Stage 1 or imply feature implementation readiness.

**References**

- [SQL CREATE USER SID/TYPE](https://learn.microsoft.com/en-us/sql/t-sql/statements/create-user-transact-sql)
- [Cosmos data actions and SDK metadata/query requirements](https://learn.microsoft.com/en-us/azure/cosmos-db/reference-data-plane-security)
- [Cosmos container-scoped RBAC](https://learn.microsoft.com/en-us/azure/cosmos-db/how-to-connect-role-based-access-control)

## Actual managed-identity verification completed — 3 November 2026

[Current evidence](evidence/managed-identity-access-2026-11-03.json) closes authoritative Stage 1 step 1: Aquarium 20 passing checks and Tracking nine, all on the existing Azure hosts with ManagedIdentityCredential(SystemAssigned). Each token object ID matched the expected host. No owner CLI credential was available to the runtime.

Aquarium’s real SQL login initially failed because the previous user SID used the identity object ID. Microsoft’s SID/TYPE syntax requires a managed identity’s client/application ID. The guarded repair changed only that known legacy contained-user mapping to client ID 2602e7fc-ad33-46fc-b893-de79db7e2ef2, retaining runtime-only membership and CONNECT. Azure/Cosmos role assignments correctly retain object IDs. Passwords, other users, shared schemas and firewall settings were untouched. The bootstrap’s explicit repair option refuses unexpected ownership or permissions.

Fresh SQL authentication and object CRUD passed. SQL denied migration, cross-product, DDL and administrative access. It also denied Tracking login.

Tracking passed Cosmos CRUD and query checks and a transactional batch within one partition. A failed batch left no partial item. Cosmos denied access to the BlastIQ container and management operations. The workload deleted synthetic Cosmos records.

The coordinator removed both SQL probe tables, temporary object grants and all three repository-specific pull and publish assignments. It confirmed their absence. The private immutable verification image remains available without embedded credentials.

Both hosts are disabled again, public access disabled, main/SCM default deny, original container settings/Always On and selected nonsecret settings restored. Logging is disabled at its original 35 MB quota. Azure retains a three-day value where the field was previously unset. That difference is explicit in the evidence and can be superseded by the intended diagnostics policy in step 7. Shared B1 remains one Linux worker.

The [probe source and recovery instructions](../../tests/Stage1.AccessProbe/README.md) and scripts/run-workload-access-verification.py make the run reproducible. Registry conditions cover only parameterpilot/access-verification. The runner reads logs through Azure management APIs while ingress stays blocked. Attempt timestamps exclude old cached results.

Package restore/audit passed after pinning the patched cryptography dependency. The verification used the installed SDK 10.0.302 and a pinned .NET runtime image. This does not validate the separate candidate product SDK 10.0.403 baseline.

Use the [authoritative checklist](../engineering/stage-1-completion-checklist.md) to track outstanding work. It replaces earlier statements about open checks. Step 2 covers configuration and vault tests. Step 3 covers migration, developer and deployment permissions and future grants for individual tables.

This work added no Stage 2 domain features. It included no commit or push.
