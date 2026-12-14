# Platform APIM/ACR deployment evidence — 30 October 2026

**Closeout update, 4 November 2026.** Stage 1 is complete and owner-accepted. The deployment notes below preserve the status at the time of each verification. [Stage 1 completion checklist](../engineering/stage-1-completion-checklist.md)

Status: Successfully deployed through main.bicep. Infrastructure checks passed. Stage 1 remains open.

The owner explicitly approved the full deployment including the three pre-existing Cosmos/Insights what-if Modify entries. Deployment platform-dev-20261030-apim-acr-020536 used azure-reference-platform's established main.bicep and actual main.dev.local.bicepparam. It completed at 13:32:31 Sydney time on 30 October (02:32:31 UTC), taking 26 minutes 50.8 seconds. Correlation ID: 68290fd5-2ad9-4bd1-9c5c-d88446ee0074. Azure template hash: 12008029426972160106. No Git commit, merge, push or PR occurred.

Verified additions in rg-platform-dev / Australia East:

- apim-adt-platform-dev: classic Developer, one unit, system-assigned identity. Gateway https://apim-adt-platform-dev.azure-api.net, observed public address 4.254.91.56. Legacy TLS protocols disabled inbound/backend. Global 503 bootstrap policy installed.
- acradtplatformdev: Basic, admin and anonymous access disabled, repository ABAC mode, acradtplatformdev.azurecr.io rejects anonymous /v2/ with 401.

The unconfigured gateway root returns 404. Azure's provider-created Echo sample requires a subscription and rejects unauthenticated access with 401. The deployment added no Parameter Pilot routes, subscription keys or application workloads. Backend source-address rules, workload image pull, JWT/OBO and owner-isolation journeys remain unverified.

Post-completion selected plan, SQL, Cosmos/400 RU and existing web/Function App snapshots exactly match pre-deployment. All seven Cosmos default/endpoint fields flagged as omitted in what-if remain unchanged. Existing blastplanning-events retains /streamId. B1 remains one worker.

Diagnostic tables retain 90 days. Existing apps remain Running. Web/API root responses show reachability only, not business-journey correctness.

Platform records include docs/deployment-2026-10-30.md and docs/evidence/platform-deployment-2026-10-30.json. Reviewed hashes identify the working tree source for deployment. They do not establish a merged Git revision. Cleanup deleted temporary compiled local parameters. Evidence contains no secrets.

Automatic review initially rejected the action. The owner then approved it explicitly. Execution succeeded without bypassing the rejection.

Only deployment/approval/evidence/runbook documentation changed during execution. Infrastructure definitions were the previously reviewed main.bicep integration. Stage 1 still requires configuration/vault topology decisions, scoped access, Local/application bootstrap, ingress/identity/delivery checks and handover. PostgreSQL remains deferred to Stage 5. Budget remains approximately A$120/month total before tax/new variable usage. This estimate establishes neither a final bill nor a hard cap.
