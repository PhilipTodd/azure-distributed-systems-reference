# Parameter Pilot Local dependencies

Status: the approved image pair passed [clean setup and restart verification](../docs/infrastructure/evidence/local-bootstrap-verification-2026-11-04.json) on 4 November 2026. The owner also verified startup, all nine checks and shutdown using SQL port 15433. See the approval in `baseline.json`. Authority: [SPEC-04](../docs/engineering/stage-2-readiness-specification.md) and [ADR-029](../docs/architecture/decisions/adr-029.md).

## Prerequisites

Run PowerShell from the repository root. Start Docker Desktop with Linux containers on x64.
Add Docker Compose, Python 3.14 and a .NET 10 SDK to PATH.
Exploratory tests used Docker Desktop 4.96.0/Engine 29.9.1, Compose 5.6.0 and SDK 10.0.302.
The accepted product SDK is 10.0.403. Step 7 covers product SDK and runtime pinning.
The databases do not require Node or Angular.

Compose accepts the SQL Server container EULA and selects Developer edition for nonproduction use.
Allow memory for the 2 GiB SQL buffer limit, process overhead and Cosmos.
The setup uses local resources and leaves host-wide Docker settings unchanged.

## Commands

The approved startup sequence is:

```powershell
python scripts/local-development.py up
python scripts/local-development.py check
python scripts/local-development.py down
```

If another service uses SQL port 1433, set `$env:PP_SQL_PORT = '15433'` in PowerShell before running the same commands. Choose a free port and use the same PowerShell session for all three commands.

`up` creates the `pp-local` project with persistent volumes and a random SQL administrator password.
It checks readiness and loopback bindings. It also pins the public emulator certificate.

| Service | Default address |
| --- | --- |
| SQL | `127.0.0.1:1433` |
| Cosmos | `https://localhost:8081` |
| Proposed emulator health check | `http://127.0.0.1:18080/ready` |
| Explorer | `http://127.0.0.1:11234` |

If a port is busy, identify its owner. Never stop another application automatically or silently change accepted ports.

`check` restores the committed package lock and runs the .NET verifier.
It tests repeatable synthetic seeds, SQL rollback, Cosmos partitioning and stale ETag rejection.
It also tests transaction commit and rollback in one partition.

`down` removes only the project containers and network. It preserves volumes and passwords.
Repeat `up` and `check` after shutdown to test persistence.
Do not use Docker prune or delete other projects' volumes.

For a fresh-volume test:

```powershell
python scripts/local-development.py verify-clean
```

The test creates a separate `pp-local-check-<random-id>` project on ports 25433, 28081, 28080 and 21234.
It checks the containers before and after recreation.
The `finally` block removes only the new test volumes. It preserves ordinary `pp-local` data.
Run one fresh check at a time because these checks share ports.
Evidence contains no passwords or personal data.

## Credentials and TLS

The setup stores the local administrator password in the ignored file `local/.runtime/<project>/sql-password`.
Windows access rules restrict the directory to the current user. POSIX systems use modes 0700 and 0600.
Compose mounts the password file. The SQL process reads the password into memory.

Local administrators can inspect local resources. Do not print, share or commit runtime files.
Keep the password and its SQL volume together. Never reuse an Azure SQL password.

Use `sa` only for local setup and fixture administration. These commands never access Azure SQL.

The coordinator captures the public emulator certificate over a fixed loopback socket and records its SHA-256 pin. SDK calls require that exact certificate on that Local port. There is no global certificate-validation bypass or trust-store change. `up` refreshes the pin after recreation. Only trust the local SQL certificate on loopback connections.

The approved GA vNext emulator does not enforce authentication. The SDK uses a Local placeholder key, not an Azure account key. Loopback binding and synthetic data are mandatory. Managed identity, permissions, RU/index performance and cloud-specific behaviour require approved Development Azure checks; emulator success is not cloud security evidence.

## Fixtures and application boundaries

`synthetic-fixtures.json` names only database `ParameterPilotLocalBootstrap`, SQL `LocalBootstrap.SyntheticFixture` and Cosmos container `local-bootstrap` with `/tankId`. Two synthetic records contain no customer identity or personal data. Temporary batch-test records are removed. Rerunning `check` restores only the reserved fixtures without duplicates; it does not erase other data or provide a general database reset.

The Aquarium migrations seed the twelve definitions from `docs/api/schemas/stage-2-seed-proposal.json`.
The Stage 1 probes use separate fixtures. They do not test the product API or Tracking containers.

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

Reuse the tool if it exists at that path. Check that all tables, indexes and migration history use `[Aquarium]`. Apply the reviewed script.

```powershell
./scripts/apply-local-aquarium-migration.ps1 -ReviewedMigrationSql $aquariumSql
```

The runner checks the local SQL port and prepares the schema.
It applies the reviewed SQL as `AquariumLocalMigrator`.
The API never runs migrations at startup.

### Configure the local API login

After the reviewed migrations, run this command from the repository root.

```powershell
python scripts/local-development.py configure-aquarium
```

The command checks the local Docker engine and the `pp-local` SQL container.
It reads the published loopback port. If you set `PP_SQL_PORT`, the port must match.
The command creates the SQL login `AquariumLocalRuntime` and maps it to the database user `AquariumLocalApi`.
The default schema is `Aquarium` in `ReferenceProjectsDb`.

The fixture user `AquariumLocalRuntime` has no login. SQL Server cannot remap this type of user.
Both database users use the [same grants](grant-aquarium-runtime.sql).
The [permission checks](verify-aquarium-runtime.sql) run under the real login before the command sets the API connection.
The API cannot administer users, modify migration history or execute worker procedures.

The command saves a random password in `local/.runtime/pp-local/aquarium-runtime-password`.
It sets `ConnectionStrings:Aquarium` in .NET User Secrets for `ParameterPilot.Aquarium.Api`.
User Secrets stores plain text outside the repository. Protect your local account.
Never print, commit or share either copy of the password.
Restart the API after configuration.

### Recover the local connection

- If the port changes or you lose the User Secret, run `configure-aquarium` again. It reuses the password.
- If the password file is missing, restore it from secure storage. The command refuses to reset an existing login.
- If both copies are lost, request a local administrator reset. Preserve the SQL volume and customer records.
- If a connection fails, check the Docker port, migration history and runtime grants.
- Check for a stale `ConnectionStrings__Aquarium` environment variable. It overrides User Secrets. Never use the fixture administrator connection for the API.

### Test SQL access

The API tests can use the actual login or impersonate the fixture user.
Set `PP_AQUARIUM_USE_RUNTIME_LOGIN` to `1` to test the login from User Secrets.
The test host checks the server, database and login before it sends API requests.
The administrator connection in `PP_AQUARIUM_TEST_SQL` supports fixture setup, checks and cleanup only.

Use the same PowerShell session as `up`. Check `PP_SQL_PORT` before the test.
The session needs access to the local administrator password file.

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
    $env:PP_AQUARIUM_USE_RUNTIME_LOGIN = '1'
    dotnet test tests/Aquarium/ParameterPilot.Aquarium.Api.Tests --no-build
    & './tests/Aquarium/ParameterPilot.Aquarium.Infrastructure.Tests/bin/Debug/net10.0/ParameterPilot.Aquarium.Infrastructure.Tests.exe'
} finally {
    Remove-Item Env:PP_AQUARIUM_USE_RUNTIME_LOGIN
    Remove-Item Env:PP_AQUARIUM_TEST_SQL
    $aquariumConnection.Clear()
}
```

If a migration fails, check `[Aquarium].[__EFMigrationsHistory]` and the tables before a retry.
The idempotent script skips migrations in the history.
After a transaction rollback, review the corrected migration before you rerun the script.
If the history and objects disagree, review a corrective migration or a backup restore.
Preserve existing data. A rollback to `0` drops the tables and requires separate approval.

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

Use the [local API login](#configure-the-local-api-login) for SQL access.
Without External ID settings, the API can report Development liveness but rejects bearer credentials.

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

Use the [SQL test procedure](#test-sql-access) to exercise the API host with synthetic tokens and fixture rows.
The other API cases can run without SQL. These tests exclude live sign-in and Tracking token exchange.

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