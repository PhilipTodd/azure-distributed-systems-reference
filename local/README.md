# Parameter Pilot Local dependencies

Status: the approved image pair passed [clean setup and restart verification](../docs/infrastructure/evidence/local-bootstrap-verification-2026-11-04.json) on 4 November 2026. The owner also verified startup, all nine checks and shutdown using SQL port 15433. Approval is recorded in `baseline.json`. Authority: [SPEC-04](../docs/engineering/stage-2-readiness-specification.md) and [ADR-029](../docs/architecture/decisions/adr-029.md).

## Prerequisites

Run from the repository root in PowerShell. Docker Desktop must be running with Linux containers on x64; Docker Compose, Python 3.14 and a .NET 10 SDK must be on PATH. Exploratory tests used Docker Desktop 4.96.0/Engine 29.9.1, Compose 5.6.0 and SDK 10.0.302. The accepted product SDK is 10.0.403; product SDK/runtime pinning remains Step 7. Node/Angular are not required just to start the databases.

Compose accepts SQL Server's container EULA and selects Developer edition for nonproduction use. Allow enough Docker memory for SQL's 2 GiB configured buffer limit plus process overhead and Cosmos; no host-wide Docker setting is changed automatically. The setup consumes this PC's resources, not Azure capacity.

## Commands

The approved startup sequence is:

```powershell
python scripts/local-development.py up
python scripts/local-development.py check
python scripts/local-development.py down
```

If another service uses SQL port 1433, set `$env:PP_SQL_PORT = '15433'` in PowerShell before running the same commands. Choose a free port and use the same PowerShell session for all three commands.

`up` creates dedicated project `pp-local` with persistent volumes, generates an independent Local SQL password, checks readiness and effective loopback-only port bindings, and pins the emulator's public certificate. SQL: `127.0.0.1:1433`. Cosmos: `https://localhost:8081`. Proposed emulator health: `http://127.0.0.1:18080/ready`; Explorer: `http://127.0.0.1:11234`. If a port is occupied, identify its owner; never stop another application automatically or silently change accepted ports.

`check` restores the committed package lock and runs the .NET verifier: repeatable synthetic seeds, SQL rollback, Cosmos partitioning, stale ETag rejection and same-partition transactional commit/rollback. `down` removes only this project's containers/network, preserving its volumes and password. Repeat `up` and `check` after stopping to verify persistence. Do not use Docker prune or delete other projects' volumes.

For a fresh-volume test:

```powershell
python scripts/local-development.py verify-clean
```

This uses a new `pp-local-check-<random-id>` project on separate ports 25433/28081/28080/21234, tests before and after container recreation, then removes only its own newly created test volumes in `finally`. Ordinary `pp-local` data is untouched. Do not run two fresh checks concurrently because they share these test ports. Evidence contains no passwords or personal data.

## Credentials and TLS

The random SQL password exists only in ignored `local/.runtime/<project>/sql-password`. Windows ACLs restrict the runtime directory to the current user; POSIX permissions are 0700/0600. Compose mounts it as a file, not a password value in manifests/arguments. The SQL process receives its required password in memory. Local administrators can inspect local resources; this is not a production secret store. Do not print, share or commit runtime files. Keep the password with its SQL volume; removing only one breaks login. Never reuse an Azure SQL password.

`sa` is bootstrap/test administration only, not the proposed Aquarium runtime account. Aquarium Local SQL users and migration commands are documented below. No Azure SQL login or password is read or changed.

The coordinator captures the public emulator certificate over a fixed loopback socket and records its SHA-256 pin. SDK calls require that exact certificate on that Local port. There is no global certificate-validation bypass or trust-store change. `up` refreshes the pin after recreation. SQL's self-signed certificate is accepted only by the verifier's hard-coded loopback connection.

The approved GA vNext emulator does not enforce authentication. The SDK uses a Local placeholder key, not an Azure account key. Loopback binding and synthetic data are mandatory. Managed identity, permissions, RU/index performance and cloud-specific behaviour require approved Development Azure checks; emulator success is not cloud security evidence.

## Fixtures and application boundaries

`synthetic-fixtures.json` names only database `ParameterPilotLocalBootstrap`, SQL `LocalBootstrap.SyntheticFixture` and Cosmos container `local-bootstrap` with `/tankId`. Two synthetic records contain no customer identity or personal data. Temporary batch-test records are removed. Rerunning `check` restores only the reserved fixtures without duplicates; it does not erase other data or provide a general database reset.

The accepted twelve scientific definitions remain in `docs/api/schemas/stage-2-seed-proposal.json`. They are not installed into invented business tables. The Aquarium migration is described below. Tracking containers and scientific seeds follow their own work. Product UI/API startup commands do not exist yet; the Stage 1 probes are separate tooling. No ownership, profile or measurement feature is claimed here.

Real Development External ID and the separate non-exportable Local OBO certificate remain the identity dependencies: [setup](../docs/infrastructure/customer-identity-setup.md). Individual Azure developer access is distinct from customer sign-in; Steps 1–4 record the effective access/denial evidence. No broader permissions or deployed workload credentials are needed by this setup.

Sources: [SQL container setup](https://learn.microsoft.com/en-us/sql/linux/quickstart-install-connect-docker), [Cosmos GA announcement](https://devblogs.microsoft.com/cosmosdb/announcing-general-availability-of-the-azure-cosmos-db-vnext-emulator/), [emulator limitations](https://learn.microsoft.com/en-us/azure/cosmos-db/emulator-linux).

## Aquarium SQL persistence

Use the same PowerShell session and SQL port as the documented Local startup above. Aquarium uses the `Aquarium` schema in Local `ReferenceProjectsDb`. The Stage 1 verifier keeps its separate `ParameterPilotLocalBootstrap` database. These steps target the fixed Local Docker SQL container.

From the repository root, generate SQL with the pinned EF tool and review the script before applying it.

```powershell
$aquariumEfTools = Join-Path $env:TEMP 'parameter-pilot-ef-10.0.14'
dotnet tool install dotnet-ef --version 10.0.14 --tool-path $aquariumEfTools
$aquariumRoot = 'src/services/Aquarium'
$aquariumSql = Join-Path $env:TEMP 'parameter-pilot-aquarium-migrations.sql'
& "$aquariumEfTools/dotnet-ef.exe" migrations script --idempotent `
  --project "$aquariumRoot/ParameterPilot.Aquarium.Infrastructure" `
  --startup-project "$aquariumRoot/ParameterPilot.Aquarium.Api" `
  --output $aquariumSql
Get-Content -LiteralPath $aquariumSql
```

If the tool is already installed at that path, reuse it. Check that the generated tables, indexes and migration history are all scoped to `[Aquarium]`. Apply the reviewed script with:

```powershell
./scripts/apply-local-aquarium-migration.ps1 -ReviewedMigrationSql $aquariumSql
```

The runner verifies the Local SQL port, bootstraps the schema and two database users without logins, then applies reviewed SQL as `AquariumLocalMigrator`. It grants `AquariumLocalRuntime` only the object permissions for this slice. Local `sa` performs bootstrap and fixture administration. The SQL integration test impersonates the runtime user on dedicated, nonpooled sessions. The API has no automatic migration on startup.

To run the SQL test, use a PowerShell session with the Local password file available to your Windows account. Build the solution before invoking the test executable. Test Explorer can also run the test when Visual Studio is launched with the same environment variable.

```powershell
dotnet build ParameterPilot.slnx
$aquariumPort = if ($env:PP_SQL_PORT) { $env:PP_SQL_PORT } else { '1433' }
$aquariumConnection = [System.Data.Common.DbConnectionStringBuilder]::new()
$aquariumConnection['Server'] = "127.0.0.1,$aquariumPort"
$aquariumConnection['Database'] = 'ReferenceProjectsDb'
$aquariumConnection['User ID'] = 'sa'
$aquariumConnection['Password'] = (Get-Content -LiteralPath 'local/.runtime/pp-local/sql-password' -Raw).Trim()
$aquariumConnection['Encrypt'] = 'True'
$aquariumConnection['TrustServerCertificate'] = 'True'
$env:PP_AQUARIUM_TEST_SQL = $aquariumConnection.ConnectionString
try {
    & './tests/Aquarium/ParameterPilot.Aquarium.Infrastructure.Tests/bin/Debug/net10.0/ParameterPilot.Aquarium.Infrastructure.Tests.exe'
} finally {
    Remove-Item Env:PP_AQUARIUM_TEST_SQL
    $aquariumConnection.Clear()
}
```

If application fails, capture the SQL error and check `[Aquarium].[__EFMigrationsHistory]` and the actual tables before retrying. The idempotent script skips recorded migrations. For a failed migration whose changes were rolled back, rerun the corrected and reviewed script. If history and objects disagree, or Local data needs to be preserved, restore a known-good Local database backup or review a corrective migration before making further changes. Rolling the initial migration back to `0` drops Aquarium tables and their data and requires separate approval. The normal Local `down` command preserves volumes.

## Aquarium External ID validation

Aquarium uses the customer tenant and the API, UI and Tracking registrations in the [registration evidence](../docs/infrastructure/evidence/customer-registrations-2026-11-03.json). Supply these nonsecret settings through the API configuration. For Local Visual Studio, add this section to the ignored `ParameterPilot.Aquarium.Api/appsettings.Development.json` in the Aquarium source folder.

```json
{
  "ExternalIdentity": {
    "Instance": "https://parameterpilotdev.ciamlogin.com/",
    "TenantId": "0e9365ce-9928-49a0-a455-73c5ad29cf34",
    "ClientId": "bcbab13c-f80e-4dc3-8e12-f94bc2491461",
    "UiClientId": "fc5f67a2-e6a2-4e3f-a49b-2b2410a6060b",
    "TrackingClientId": "df2085cf-7b78-4c21-99fb-70f46b48490a"
  }
}
```

Provide the Aquarium runtime connection through `ConnectionStrings__Aquarium` or the corresponding secret-backed configuration. The administrator fixture connection in `PP_AQUARIUM_TEST_SQL` is for SQL integration tests. An API without External ID settings can still report Development liveness and rejects bearer credentials.

The UI read and write policies require the configured UI client and their corresponding delegated scope. The Tracking policy requires the configured Tracking client and `Aquarium.Read`. Use that policy for the future API-025 route and retain its independent tank ownership check. Resolve the internal user after the route policy succeeds. Resolution looks up the validated `tid` and `oid` in Aquarium SQL and fails closed if there is no mapping. The lookup uses the existing unique key and performs no account creation.

Run the API tests with `dotnet test tests/Aquarium/ParameterPilot.Aquarium.Api.Tests` from the repository root or use Visual Studio Test Explorer. They use signed synthetic tokens with in-memory discovery metadata and verification keys. The Local SQL test verifies the persisted mapping under the scoped runtime principal.

### Protected profile and tank routes

| Method and route | Required UI scope |
| --- | --- |
| `GET /api/v1/me/profile` | `Aquarium.Read` |
| `PUT /api/v1/me/profile` | `Aquarium.Write` |
| `POST /api/v1/tanks` | `Aquarium.Write` |
| `GET /api/v1/tanks/{tankId}` | `Aquarium.Read` |

The profile update accepts an explicit `measurementSystem`. Tank creation requires a completed profile and a single `Idempotency-Key` header. An identical replay returns the original `201`, resource location, ETag and body. A conflicting reuse returns `409`. Both absent and cross-owner tank reads return the same `404`. Write requests use uncompressed UTF-8 JSON and are limited to 64 KiB.

Regenerate and review the Local migration SQL before running the SQL-backed API test. The `WidenTankNameForUnicode` migration allows 100 Unicode code points to round-trip when some need two UTF-16 code units. The reverse migration refuses to shrink the column while any stored name exceeds the previous width.

With the Local SQL fixture running and `PP_AQUARIUM_TEST_SQL` set as shown above, run `dotnet test tests/Aquarium/ParameterPilot.Aquarium.Api.Tests` or use Test Explorer. The opt-in test exercises the actual API host and SQL stores with synthetic signed tokens and fixture rows. The other API cases can run without SQL. Live customer sign-in and the Tracking token exchange are outside this test run.

### Parameter selection, discovery and API-025

Regenerate the reviewed migration SQL and apply it to Local SQL before running the SQL-backed API tests. The `AddParameterDefinitions` migration installs all 12 approved built-in definitions at revision 1. Aquarium keeps revision rows separately from the definition's active state and the tank's selection. The Local migration runner grants runtime read access to the catalogue, selection read/write access and the tank revision/timestamp updates needed by this feature.

| Method and route | Caller and scope |
| --- | --- |
| `GET /api/v1/tanks/{tankId}/parameter-definitions` | UI with `Aquarium.Read` |
| `PUT /api/v1/tanks/{tankId}/parameter-definitions/selection` | UI with `Aquarium.Write` |
| `POST /internal/v1/tanks/{tankId}/measurement-validation-context` | Tracking with delegated `Aquarium.Read` |

Use the ETag from the tank GET or the last successful selection PUT as the next selection request's `If-Match`. An empty selection is allowed. Discovery returns the current rules for active selected definitions. For API-025, submit definition ID and revision pairs in one request. The caller must own the tank and have completed their profile. A stale revision returns `409`. An inactive, unknown or unselected definition makes the entire batch ineligible.

Run the Aquarium API tests with `PP_AQUARIUM_TEST_SQL` configured as above to exercise the three endpoints through the real API host against Local SQL. The test uses signed synthetic UI and Tracking tokens and the Local runtime principal. A live Tracking token exchange and deployment require separate verification.

### Aquarium outbox worker

The isolated .NET 10 Functions project contains the `PublishAquariumOutbox` timer. Review and apply the latest Aquarium migration SQL before testing the relay. `AddAquariumOutboxRelayState` adds a filtered pending index, restart-safe leases and publication state. The migration runner grants the Local worker permission to execute the claim and finish procedures. It gives the worker no direct access to tables.

With the same `PP_AQUARIUM_TEST_SQL` setting used above, run `dotnet test tests/Aquarium/ParameterPilot.Aquarium.Worker.Tests`. Its opt-in SQL test uses an isolated, disposable database created on the verified loopback SQL instance and a recording Service Bus sender. It checks SQL permissions, competing claims, broker outage, poison handling, and recovery from a send that completed before SQL acknowledgement. The other tests inspect the actual messages constructed by the Service Bus adapter.

#### Configuration for a later activation

| Setting | Value or purpose |
| --- | --- |
| `FUNCTIONS_WORKER_RUNTIME` | `dotnet-isolated` on Functions v4. |
| `AzureWebJobs.PublishAquariumOutbox.Disabled` | Keep `true` while reviewing deployment and permissions. |
| `AquariumOutboxSchedule` | Proposed starting schedule `0 */1 * * * *` in UTC. |
| `AzureWebJobsStorage` or identity-based equivalent | Functions host storage, configured separately from the Aquarium database. |
| `ConnectionStrings__Aquarium` | Aquarium SQL connection using the worker's managed identity for Development. |
| `AquariumOutbox__ServiceBusNamespace` | Fully qualified namespace. The worker sends to `aquarium-events` using its managed identity. |

Before activation, verify the runtime, timer extension, Always On and headroom on the existing dedicated plan, and effective access for the worker's own identity. Grant Service Bus Data Sender on the topic and SQL execute on only `[Aquarium].[ClaimOutboxMessage]` and `[Aquarium].[FinishOutboxMessage]`. This change carries no deployment, queue/subscription provisioning or role assignment in Development.

Each tick processes at most ten events, with a 20-second send deadline per event and a two-minute lease. Failed sends retry with jittered backoff up to 15 minutes. A crash after broker acceptance can cause duplicate delivery with the same message ID. The relay retains published and quarantined records. Inspect the failure code and message ID under operator access. Once a poison issue is corrected, review a targeted replay that preserves the original ID and records the operator, reason, and result. The migration refuses to roll back after relay attempts exist, so preserve publication state in any recovery.