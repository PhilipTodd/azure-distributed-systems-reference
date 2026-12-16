# Hybrid Local development and developer access

Version: 0.5 | Date: 16 December 2026 | Status: Approved Local dependencies and owner startup verified

Authority: [ADR-029](../architecture/decisions/adr-029.md). Initial environments are [Local/dev](environments.md).

## Dependency strategy

Run service code and practical databases/storage locally. Use emulators only for verified supported behavior. Unit/failure tests use deterministic doubles. Use selected approved dev Azure dependencies for identity or unsupported local features, and run real Azure integration checks before accepting broker/security/transaction behavior. In-memory substitutes do not establish cloud parity.

The image/port baseline is SPEC-04 in the [readiness specification](../engineering/stage-2-readiness-specification.md). The previous non-vNext Cosmos digest returned registry HTTP 404. On 3 November the owner approved the GA vnext-EN20261019 replacement, retaining the approved SQL image and ports. The combined approved images passed nine checks before and after restart on 4 November.

Cleanup removed disposable containers, volumes and passwords. See the [setup instructions](../../local/README.md) and [verification evidence](../infrastructure/evidence/local-bootstrap-verification-2026-11-04.json). The owner confirmed startup, all nine checks and shutdown using SQL port 15433.

## Test the Aquarium API with Swagger UI

1. In Visual Studio, set `ParameterPilot.Aquarium.Api` as the startup project.
2. Select the `https` or `http` profile.
3. Push F5. The default browser opens Swagger UI at `/swagger`.
4. To test a protected operation, select **Authorize**. Enter your development access token without the `Bearer` prefix.
5. Select **Try it out** for the operation. Supply the required inputs. Select **Execute**.

The HTTPS profile serves [Swagger UI](https://localhost:7092/swagger) and the [OpenAPI document](https://localhost:7092/swagger/v1/swagger.json).
The HTTP profile uses `http://localhost:5196/swagger`.
Use HTTPS for tokens. Never share a token or save it in a project file.

Swagger requires the `Development` environment and a loopback connection.
Do not expose the local API through a reverse proxy.
Each operation retains its authorization policy. The internal validation operation requires the Tracking identity.

For tank creation, supply a new `Idempotency-Key` of 16 to 128 characters.
Reuse the key only for a retry of the same request.
For a parameter selection update, copy the current tank's quoted `ETag` into `If-Match`.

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
