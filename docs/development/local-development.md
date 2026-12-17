# Hybrid Local development and developer access

Version: 0.6 | Date: 17 December 2026 | Status: Approved Local dependencies and owner startup verified

Authority: [ADR-029](../architecture/decisions/adr-029.md). Initial environments are [Local/dev](environments.md).

## Dependency strategy

Run service code and practical databases/storage locally. Use emulators only for verified supported behavior. Unit/failure tests use deterministic doubles. Use selected approved dev Azure dependencies for identity or unsupported local features, and run real Azure integration checks before accepting broker/security/transaction behavior. In-memory substitutes do not establish cloud parity.

The image/port baseline is SPEC-04 in the [readiness specification](../engineering/stage-2-readiness-specification.md). The previous non-vNext Cosmos digest returned registry HTTP 404. On 3 November the owner approved the GA vnext-EN20261019 replacement, retaining the approved SQL image and ports. The combined approved images passed nine checks before and after restart on 4 November.

Cleanup removed disposable containers, volumes and passwords. See the [setup instructions](../../local/README.md) and [verification evidence](../infrastructure/evidence/local-bootstrap-verification-2026-11-04.json). The owner confirmed startup, all nine checks and shutdown using SQL port 15433.

## Test the Aquarium API with Swagger UI

### Connect Aquarium to SQL Server

After the [local migrations](../../local/README.md#aquarium-sql-persistence), run `python scripts/local-development.py configure-aquarium` from the repository root.
Restart the API. The Development host reads `ConnectionStrings:Aquarium` from .NET User Secrets.
The local SQL login uses the `AquariumLocalApi` database user.
Only the loopback connection trusts the local SQL certificate.
See [local connection recovery](../../local/README.md#recover-the-local-connection) for port changes and lost passwords.

Azure App Service uses its own [managed identity](../infrastructure/scoped-data-access.md) for Azure SQL.
Keep the Azure connection passwordless and require certificate validation.
Never deploy the local connection string or copy the local password to Azure.

### Configure the local API

Use the `Development` environment and a loopback connection. Do not expose Swagger through a reverse proxy.
Copy the [ExternalIdentity settings](../../local/README.md#aquarium-external-id-validation) into the API's ignored `appsettings.Development.json`.
Keep the other settings.
Use the runtime database account. Never use the administrator fixture connection.

The Development UI registration needs this single-page application redirect URI.
`https://localhost:7092/swagger/oauth2-redirect.html`.
The UI uses OAuth 2.0 authorization code flow with Proof Key for Code Exchange (PKCE) and S256.
Do not supply a client secret.

Use a Development customer with a row in `Aquarium.Users`.
The tenant and object IDs must match the customer's `tid` and `oid` claims.
Sign-in does not create a database user.

### Sign in and test a request

1. In Visual Studio, set `ParameterPilot.Aquarium.Api` as the startup project.
2. Select the `https` profile. Push F5 to open [Swagger UI](https://localhost:7092/swagger).
3. Select **Authorize**. Under **ExternalID**, select `Aquarium.Read` for reads and `Aquarium.Write` for writes.
4. Select **Authorize** under **ExternalID**. Complete the email passcode prompt in the Microsoft window.
5. Close the authorization dialog. Expand `GET /api/v1/me/profile`. Select **Try it out**, then **Execute**.

Expect HTTP 200 for a mapped customer. Swagger sends the access token automatically.
For a write test, use `PUT /api/v1/me/profile` with a test account.
The internal validation operation requires the Tracking identity. The UI token cannot authorize that call.

For tank creation, supply a new `Idempotency-Key` of 16 to 128 characters.
Reuse the key only for a retry of the same request.
For a parameter selection update, copy the current tank's quoted `ETag` into `If-Match`.

### End the session

Select **Authorize**, then **Logout** under **ExternalID**. Reload the page to clear displayed request details.
Swagger keeps authorization in memory. Local logout does not end the Microsoft browser session.
Never share tokens, authorization codes, passcodes, request traces or screenshots of authenticated requests.

### Troubleshoot sign-in

- **ExternalID is absent.** Check the HTTPS address, identity settings and [OpenAPI document](https://localhost:7092/swagger/v1/swagger.json). The HTTP profile at `http://localhost:5196/swagger` does not offer interactive sign-in.
- **Redirect mismatch.** Check the exact callback in the Development UI registration. Preserve the other callbacks.
- **Canceled sign-in or HTTP 401.** Close the sign-in window. Start authorization again. Check the tenant and Aquarium audience if the failure continues.
- **HTTP 403.** Check the UI client ID, delegated scope and customer mapping. Check tank ownership for tank operations.
- **Database error.** Check the runtime connection and local Aquarium migrations.

## Developer identity

Use each developer's own Microsoft Entra identity and scoped dev permissions via an approved Azure CLI/Visual Studio or equivalent login. Do not copy App Service/worker credentials or share a developer account. Keep migration/administration elevation separate. Aquarium-owner sign-in remains External ID. Developer resource access is not that customer flow.

Managed identity is the deployed workload approach, not assumed to exist on a developer machine. Unavoidable local credentials stay in User Secrets/equivalent untracked settings. No production credentials/data. Concrete scoped roles and effective Azure verification are recorded in the [delivery access runbook](../infrastructure/delivery-access.md). The owner's administrator login is not evidence of ordinary developer access.

## Acceptance evidence

A fresh developer can follow reproducible instructions, start the approved local dependencies, run deterministic tests, access only permitted dev services with their own identity and show emulator/cloud differences. No credentials enter source/logs/browser build. Record commands/results only once runnable assets exist.

See [configuration policy](../infrastructure/configuration-and-secrets.md) and [technology baseline](../engineering/technology-baseline.md).

## Stage 2 identity configuration — accepted 21 October 2026

ID-15 in [ADR-009](../architecture/decisions/adr-009.md) requires explicit localhost redirects. Use a separate Local certificate for Tracking On-Behalf-Of (OBO) calls. Protect the private key with appropriate permissions outside source control. Development uses its registered certificate in Key Vault.

Limit runtime and developer permissions to the minimum necessary. Register both public certificates. Setup must resolve paths, thumbprints, loading, rotation and compatible tools. Never copy private credentials into browser assets or documentation.

## Minimum Stage 2 Local setup — accepted 21 October 2026

DEV-03: minimum Stage 2 Local setup runs Angular UI and Aquarium/Tracking APIs directly through development tooling. Docker Compose starts SQL Server Developer and Cosmos DB NoSQL emulator containers. Use a small repeatable synthetic seed set. Actual Development External ID supports customer authentication/OBO. Select/pin supported compatible container/tool versions after verification. No preview assumption or floating latest pin. Local certificate and secrets follow ID-15/ADR-027.

Emulator/container results are not proof of Azure parity. Check required operation support, including same-container/partition transactions, and real Development identity/permissions/cloud behavior. If a required operation is unsupported locally, use the approved Development dependency for that check rather than building an inaccurate substitute. No unapproved resource creation/spend implied.

Advisor/PostgreSQL/photo dependencies wait for their stages. Add Service Bus and workers when the authorized implementation slice requires them. Preserve core synchronous transaction/outbox design and do not fabricate broker-delivery evidence. Docker Compose manages dependencies, not a requirement to containerise local UI/APIs. No Compose file, dependencies, seeds, projects or resources created in this documentation update.
