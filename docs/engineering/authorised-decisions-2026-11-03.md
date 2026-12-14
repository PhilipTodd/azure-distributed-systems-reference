# Authorized decisions — 3 November 2026

**Closeout update, 4 November 2026.** The owner accepted Stage 1 and merged the handover in [PR #47](https://github.com/PhilipTodd/azure-distributed-systems-reference/pull/47). The dated entries below preserve the decisions and status at the time. [Stage 1 completion checklist](stage-1-completion-checklist.md)

## Step 6 Local setup preparation

The owner instructed “Proceed” after the Local dependency/bootstrap/synthetic-data work split. Scope includes Compose for SQL Developer/Cosmos, safe Local credential handling, isolated fresh-volume tests and documentation. The instruction excludes Azure changes, product schemas, feature implementation and Git publication.

The agent initially tested newer fixed SQL/Cosmos GA images before finding the more specific accepted SPEC-04 pins. That exploratory test passed nine dependency checks before and after restart and removed its disposable resources. It is explicitly not evidence for the approved baseline.

The agent corrected the SQL manifest to use the approved digest and default SQL/Cosmos ports 1433/8081. The approved non-vNext Cosmos digest returned Docker not-found and independent Microsoft registry HTTP 404. The agent prepared a GA vnext-EN20261019 replacement with a fixed digest for owner review. Normal startup required explicit owner approval for the replacement.

 Six offline boundary checks and the dependency audit passed. [Setup and pending decision](../../local/README.md).

The owner subsequently replied “Approve the tested GA replacement”. This authorizes adopting vnext-EN20261019 at sha256:db53613dae19d0a3d5ad50688d14aa6e957af082dafea56b52e1bd3a6b3f1406 while retaining the approved SQL digest and ports. The baseline gate now records that actual approval. The approved SQL digest independently passed three checks before cleanup removed its disposable resources. A final combined clean-run and owner startup confirmation remain pending.

Automatic approval review failed due to the account usage limit before the final test/build/disposable-password cleanup command executed. It did not determine the action unsafe. The agent did not bypass the rejection or retry the command. The seventh offline test for the approval check remained pending. Step 6 remains incomplete. No Azure or Git publication action occurred.

## Step 5 hosting and ingress verification

The assistant explained concurrent B1 hosting, container startup with managed identities and narrow APIM and backend restrictions. The explanation covered independent token, caller and scope tests, browser checks and evidence. The owner instructed “Proceed”.

The instruction covers limited PP host activation, temporary publication and pull permissions for the repository and isolated PP routes in APIM. Keep B1. The owner excluded changes to other products, broad inbound rules, plan upgrades, product features and Git publication. See [execution and limits](../infrastructure/hosting-ingress-verification.md).

Eight initial network checks, nine actual customer and deployed OBO checks and three coordinator safety tests passed. The owner confirmed all nine browser checks passed and BlastIQ worked normally. Two minimal private .NET 10 hosts ran concurrently. Plan memory reached 86% in the available samples. These results do not guarantee product capacity.

The agent kept evidence of the initial coordinator timeout and metrics window failures and fixed both problems. Cleanup restored the original hosts, restrictions, container configuration, logging, registry conditions and shared settings. It removed temporary APIs, grants and the diagnostic SCM exception. An independent Azure check found both PP hosts disabled and only the original echo API present. The local verification server stopped.

Step 5 met the Stage 1 feasibility criteria. Product images and feature authorization still require later checks. No Git commit, push, branch creation, merge or PR action occurred.

## Step 4 customer identity setup and verification

The owner instructed “Proceed” after the Step 4 setup/work split, OBO explanation and dedicated customer-tenant explanation, then “continue” during validation.

ADR-009/ID-15 covers this scope. The setup includes a dedicated Development External ID customer tenant, three registrations, per-service delegated scopes/audiences, explicit Local/Development callbacks, email-passcode user flow and separate Local/Development Tracking OBO certificates. The setup excludes social federation, paid residency options, unused service identities and product features.

The owner created the External tenant in the portal with AU and Go-Local No. The owner completed administrator Authenticator enrollment. The agent checked the CIAM tenant, domain and Global Base-A0 resource. The existing main.bicep adopted the ownership tags. Deployment pp-customer-identity-dev-20261103 Succeeded.

The agent configured registrations and scoped delegated consent through Graph and the email-only UI flow through the authorized portal. The CLI received no broader identity provider permissions to bypass the Graph 403.

The existing Tracking vault generated the Development private key. The separate Local key remains non-exportable in CurrentUser/My. Registration included only public certificates. Cleanup removed temporary setup and registry grants, restored registry conditions and disabled the restored API hosts. Six Tracking checks for certificate loading, signing and isolation passed without SQL or Cosmos operations.

The owner created a customer account with a personal email and entered the emailed passcode directly. Nine initial OBO checks passed. The verifier incorrectly expected a broadly consented UI token to lose Write when the request specified only Read. The original evidence retains that failure.

The corrected verifier checks a genuine read-only OBO token against an HTTP scope probe (403). A consented UI token serves as the positive control (204). Signature, issuer and audience checks still apply. All twelve token and OBO checks passed.

The owner confirmed sign-out, switching to a second account and successful verification. The evidence excludes personal customer email, passcodes, tokens and private keys.

Step 4 passed the Stage 1 checks. Actual product API/APIM/ownership checks remain later implementation/hosting gates. The agent stopped the Local verifier after testing. [Runbook and evidence](../infrastructure/customer-identity-setup.md). No Git commit, push, merge or PR action occurred.

## Step 3 controlled migration/developer/delivery access

After reviewing the proposed permission structure, the owner asked for the concrete changes, clarified the Entra deployment identity and existing SQL migration role, and discussed migrations running as a separate protected GitHub job. The owner then instructed: “Proceed with the work required for stage 3.” In context this authorizes Stage 1 Step 3, not Stage 3 product features.

Authorized scope: two dedicated PP Entra applications/service principals with environment-scoped GitHub OIDC. PP developer security group containing the owner. Scoped app/website release, exact PP registry repository access and developer read grants.

Migration/developer contained SQL users and role memberships. Future object-grant manifest tooling. Protected dev/dev-migrations GitHub environments with nonsecret variables. Bounded temporary verification identity/host activation/grants and synthetic probes followed by cleanup.

The existing Owner/SQL administrator memberships, legacy identities, hosting spend, passwords and other products remain outside changes. GitHub workflow execution and coordinated legacy cutover remain Step 7. This instruction does not authorize a commit, push, merge or PR completion.

The [delivery access runbook](../infrastructure/delivery-access.md) and linked evidence describe the setup and limits of the checks. GitHub environment protections alone do not prove that a protected GitHub OIDC job ran.

Outcome: two PP applications/service principals and one owner-member developer group. Two protected GitHub environments and separate OIDC trusts/nonsecret variables. 13 scoped Azure permission resources deployed through existing main with website/host/data provisioning excluded. Two contained SQL principals and controlled role memberships. Empty future object-grant manifest/tooling.

Twenty SQL role checks, 26 real developer-profile checks, four actual group data reads and ten runtime registry-token checks passed. Cleanup removed the temporary identity, grants and SQL probes. It reversed host activation and restored the original registry conditions.

The agent recorded one failed probe startup and fixed the CLI assignment collision before the tests passed. SQL group login remains distinct from profile verification, and actual release/migration OIDC execution/publication stays in Step 7. No Git publication/merge performed.

## Authoritative Stage 1 remaining work

The owner adopted the eight-item remaining-work list from 2 November as authoritative and instructed that the work continue today. That list is now maintained in [the Stage 1 completion checklist](stage-1-completion-checklist.md). Earlier inventories and individual runbooks do not add feature-development prerequisites to this list.

## Step 1 real-identity verification

After the assistant explained the minimal verification workload, temporary image publication/repository grants, closed host activation, SQL/Cosmos permission tests, cleanup and evidence, the owner instructed: “Proceed with the tasks for step 1 and report your actions here.” This authorizes that scoped verification, including temporary host activation and narrow registry permissions, not public ingress, broad roles, password reset, feature implementation or other Stage 1 steps.

Actions: build/publish an immutable private .NET verification image. Create two synthetic Aquarium SQL tables and temporary object grants. Grant the two real host identities repository-conditioned pull access and the owner repository-conditioned publication access. Run each identity sequentially with public/SCM ingress blocked. Remove synthetic data, tables/grants and all three temporary registry assignments. Restore disabled hosts, container/selected settings and logging controls.

The first real SQL login exposed a defect in the previous SID bootstrap. A managed identity needs its verified client/application ID for the SID/TYPE SQL user mapping. The earlier mapping used the object ID.

The repair replaced only the known legacy Aquarium user. The replacement retained runtime-only membership and CONNECT and owned no objects or schemas. The repair granted no wider access and changed no SQL password. The bootstrap now resolves and checks both IDs. Azure RBAC and Cosmos grants still use the object ID.

Outcome: 29 actual managed-identity checks passed (Aquarium 20, Tracking 9). Both hosts are disabled again. SQL synthetic objects/object grants and temporary registry assignments are absent. Shared B1 remains Linux, one worker.

Cleanup disabled logging and restored the original 35 MB quota. Azure retains a three-day retention value where it was previously unset. The evidence records this difference explicitly.

[Evidence](../infrastructure/evidence/managed-identity-access-2026-11-03.json) records the actual identities, image digest, checks and cleanup. The test copied or logged no customer rows, SQL passwords or managed identity tokens. The private image remains as a reproducible artifact.

Changes remain local on codex/pp-scoped-data-access. This instruction excludes Git publication and merge. Step 1 passed its checks. Steps 2–8 remain outstanding.

## Step 2 real-identity configuration/vault verification

After the assistant explained own-store/vault reads, cross-service denial, runtime mutation/admin denial, synthetic content creation, temporary setup permissions/host activation and cleanup (including Key Vault soft-delete retention), the owner instructed: “Proceed with step 2”. This authorizes those bounded tests, not new production secrets, runtime write grants, public ingress, secret purge or other Stage 1 work.

The agent extended the existing managed-identity-only container in configuration mode. The agent prepared one synthetic key/value per store and a random disposable secret per vault. The owner temporarily held content setup roles on four PP resources and conditional registry publication and pull roles. Two metadata-only vault Reader roles enabled the final asynchronous soft-delete checks.

 Workload permanent read roles remained unchanged. The agent kept secret values out of source, image settings, logs and evidence. The image received expected hashes only. The mode makes no SQL/Cosmos call.

Thirty managed identity checks passed (15 per host). The probes replaced earlier assumptions about metadata lists with two no-op administration requests. PUT attempted to write the existing read assignment unchanged. PATCH attempted to write the existing resource tags unchanged. Both requests failed as expected. The tests required no additional runtime grants.

Cleanup disabled both hosts and blocked ingress. It restored the exact container configuration, selected settings and logging from the start of this run. No synthetic keys or active test secrets remain.

The existing 90-day protection retains two disposable secrets after soft deletion. Checks confirmed deletion and purge schedules without a purge attempt. Cleanup removed all nine temporary assignments. Permanent runtime read assignments and management settings stayed unchanged. The private immutable image remains available. See [evidence](../infrastructure/evidence/configuration-vault-access-2026-11-03.json).

Steps 1 and 2 passed the authoritative checks. Steps 3–8 remained pending at this point. No Git commit, push, merge or SQL password change occurred.
