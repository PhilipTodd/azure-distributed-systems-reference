# Security architecture

Version: 0.17 | Date: 21 October 2026 | Status: Accepted identity approach. Other controls retain their recorded status.

## Identity

Angular uses the Microsoft Entra External ID authorization code flow with Proof Key for Code Exchange (PKCE). The flow returns an API access token. Azure API Management (APIM) checks the token. Each API independently checks issuer, audience, signature, lifetime and scopes.

Map trusted identity claims to an internal user. Never use email to establish ownership.

Check tank access for every resource operation. Workloads use managed identities and narrow roles. Workload authentication alone grants no access to arbitrary owner data. Require verifiable actor and tank context for delegation. Control and audit operator access separately.

ADR-009 accepts the identity approach. The sections below describe initial sign-in and later approvals. Tenant, registration, claim, role, session and delegation settings still need checks.

## Threat model

| Threat | Control / verification |
| --- | --- |
| Cross-owner access | Resource checks and negative integration tests |
| Forged/replayed billing event | Signature verification, durable deduplication, provider reconciliation |
| Unsafe upload | Quarantine, size/dimension checks, scan/decode and private download |
| Oversized upload or client bypass | Tracking authentication, 5,242,880-byte limit, bounded buffering, 413 and cleanup. No browser upload SAS. |
| Prompt injection | Untrusted-data boundaries, scoped retrieval, no mutation tools, evaluations |
| Cost exhaustion | Quotas, concurrency limits and global spending controls |
| Shared-platform lateral access | Separate identities and least-privilege data roles |
| Continuous integration credential theft | Federation, restricted environments and isolation for untrusted pull requests |
| Supply chain compromise | Locked dependencies, scanning, software bill of materials (SBOM) and image provenance |
| Deleted data restored | Deletion ledger and post-restore reconciliation |

## Integration boundaries

The dedicated payment webhook checks provider credentials instead of owner bearer tokens. Check signatures against the original request bytes the provider requires. Enforce replay controls. A browser redirect never grants premium access. If events arrive out of order, reconcile provider state before accepting changes.

Prefer managed identities. Store secrets in Key Vault. Restrict cross-origin resource sharing (CORS). Require Transport Layer Security (TLS). Review network exposure. Keep Blob storage private.

Exclude sensitive payloads from diagnostics. Before Xero integration, design OAuth permissions, token lifecycle and accounting retention.

Review trust boundaries between browsers and gateways, services, stores and brokers, artificial intelligence (AI) and retrieval systems, and external integrations. Record who owns and accepts each residual risk. This document does not report a completed penetration test.

## Accepted upload enforcement and image-context boundary

The user interface (UI) gives early feedback. Tracking counts actual file bytes and rejects overflow before writing to Blob. It removes temporary data after failures or cancellation. Content-Length alone cannot establish size.

Align gateway, host and request limits with bounded multipart overhead. Implementation planning must address rate limits, concurrency, timeouts and resource limits for decoded images.

Keep original photos private. They may contain embedded metadata. Include originals in owner deletion and retention policies. Serve only ready derivatives after checking access. Exclude photos, Blob access URLs and image embeddings from all AI context.

[ASP.NET Core upload guidance](https://learn.microsoft.com/aspnet/core/mvc/models/file-uploads) covers streaming and request limits. The [shared access signature (SAS) specification](https://learn.microsoft.com/en-us/rest/api/storageservices/create-user-delegation-sas) defines permissions and expiry. It sets no application byte limit per upload.

## Accepted worker baseline — 20 October 2026

See the [asynchronous processing design](asynchronous-processing.md). Each worker uses only its service's stores. Core operations stay synchronous with local outboxes. Durable jobs handle advice and photos asynchronously.

One Service Bus namespace routes commands and events. Services send telemetry directly without a business queue. Check capacity and concurrency on the shared plan.

## Accepted schema/container isolation

Limit Aquarium runtime identities to the Aquarium schema in ReferenceProjectsDb. Scope the migration identity and history separately. Limit Tracking data roles to its containers in ReferenceProjects. Partition keys grant no access. Check ownership independently.

Test that identities cannot access other projects' schemas or containers. Deployment to shared scopes requires explicit delegation. Never grant database owner rights to runtime identities. Application deployment cannot change platform capacity or policies.

## Accepted identity enforcement

The customer PKCE flow returns an API access token. APIM checks it first. Each API repeats the checks independently. Aquarium maps the validated stable identity to an internal user and controls tank access. Email and user IDs from headers or request bodies cannot establish ownership.

Managed identities authenticate workloads only. Preserve verifiable actor and tank context. Repeat access checks for protected work and results as required. Keep bearer tokens out of messages and logs. If required checks or context are unavailable, deny access.

ADR-009 distinguishes customer and workload tokens. The later decisions below refine registration, issuer, audience, permissions, session and multifactor authentication (MFA) requirements.

## Accepted Development ingress and secrets decisions

ADR-026: Browsers may call APIs only through APIM. Restrict public HTTPS backends to verified APIM and required workload sources. Deny all other traffic. Check each token, role and tank operation independently.

The design requires narrow, reliable source addresses. Do not allow entire regions or substitute CORS or headers for source restrictions. Defer Front Door and the web application firewall until release preparation.

ADR-027: Store nonsecret settings and feature flags in App Configuration. Keep unavoidable secrets in Key Vault. Deployed workloads use managed identities for reads. Keep local secrets outside source control. Never assume local storage encrypts them.

Exclude secrets from Angular, source code, logs and images. Enforce isolation independently of prefixes and labels. Exact grants and implementation settings for refresh, rotation and failure handling remain open. The sections below describe the accepted policies.

## Accepted service-level configuration and secret isolation

ADR-027 limits each Aquarium, Tracking and Advisor API and worker to the settings and secrets it needs. Grant each workload independent minimum permissions. Services may share nonsecret settings with explicit approval. No service automatically gains access to another service's secrets.

Separate configuration management for deployment from runtime reads. Runtime identities cannot administer settings or secrets. Deployment permissions grant no general access to platform resources or secrets.

Use negative access tests to check isolation. Prefixes and labels alone cannot enforce boundaries. If shared hosting cannot enforce isolation, propose separate stores and vaults for approval. See ADR-031 for the later decision on resources exclusive to Parameter Pilot.

Exact grants, developer role assignments and operational details remain open. See the [access matrix](../infrastructure/configuration-and-secrets.md).

## Accepted local identity and operational configuration policies

ADR-029: Developers use individual Entra identities and approved sign-in methods with limited Development permissions. Never share accounts or copy workload credentials. Elevate administrative access separately. Customer sign-in uses External ID independently.

ADR-027: Load configuration at startup. Apply changes through a controlled restart. Defer dynamic flags.

Operators control rotation and check provider support before overlapping credentials. If required configuration is unavailable at startup, do not report Ready. Limit retries.

During a configuration outage, continue with loaded settings only while authorization and downstream access remain valid. Never use insecure fallback settings or report a failed job as successful. Implementation details, grants and timing remain open.

## Accepted customer account-isolation safeguards — 21 October 2026

[ADR-009](decisions/adr-009.md) and [ID-06–08](../engineering/authorised-decisions-2026-10-21.md) specify a dedicated customer External ID tenant. Use its tenant-specific ciamlogin.com authority. Start with local email passcodes. Defer social and federated sign-on. Do not use workforce B2B guest invitations for customer registration.

A personal Microsoft account and a customer account remain separate even when they share an email address. Never link accounts or infer ownership from email alone. Never use Microsoft federation as an implicit fallback.

APIM and each API check the expected issuer, audience, signature, lifetime and permissions. Aquarium maps a stable identity qualified by issuer and tenant to an internal user. Separate session domains support isolation but cannot replace token checks.

Show the active customer account. Let customers sign out or switch accounts. Existing customer single sign-on (SSO) may continue. An email passcode alone does not constitute MFA.

Test simultaneous Microsoft and customer sessions in one browser with the same email address. Check that the system rejects the wrong issuer and denies access across accounts. Exact session settings, tenant setup and remaining MFA details still need checks.

## Accepted customer MFA sequencing

ID-09 in [ADR-009](decisions/adr-009.md) permits customer sign-in without mandatory MFA through Stages 1–5. Before public commercial launch, Stage 6 must reassess MFA, account recovery and protection for subscription and billing changes. Reassess earlier if risk, data or capabilities change materially.

Separate policies govern administrators and platform access. Privacy, ownership, token checks and account isolation remain mandatory. Private user data remains sensitive.

## Accepted customer session handling

ID-10 in [ADR-009](decisions/adr-009.md) selects the supported localStorage token cache in Microsoft Authentication Library (MSAL) Angular. Get and renew tokens silently where possible. Request interactive sign-in when necessary.

Use supported MSAL sign-out and cache cleanup. Start External ID sign-out. Coordinate account changes and sign-out across open tabs. Cached tokens still require issuer, audience, expiry, permission and ownership checks. Existing tokens can remain valid after sign-out.

The localStorage cache supports return visits and multiple tabs but leaves more state on shared devices. JavaScript can access it. Protect against cross-site scripting (XSS) and compromised dependencies. The application cache and External ID cookies have separate lifecycles.

Keep unsaved measurements only in memory while the same user authenticates again. Clear them on explicit sign-out or when a different user signs in. Never infer permission to persist drafts. Exact tenant session durations and policies remain open.

## Accepted customer API permissions

ID-11 in [ADR-009](decisions/adr-009.md) separates delegated customer read and write permissions for Aquarium and Tracking. ID-15 confirms the proposed names Aquarium.Read, Aquarium.Write, Tracking.Read and Tracking.Write. Check exact identifiers, audiences and route policies. Define Advisor permissions at Stage 5.

APIM and receiving APIs enforce applicable scopes. Check tank ownership independently. API permission alone never proves access to a tank. Write does not implicitly include Read. Workloads have separate permissions.

Test denial for insufficient scopes, tokens for another service, writes with read-only permissions and requests across owners.

## Accepted synchronous API delegation

ID-12 in [ADR-009](decisions/adr-009.md) specifies OAuth On-Behalf-Of (OBO) for synchronous API calls on behalf of customers. Tracking gets a delegated token for Aquarium. Aquarium checks the token, permission, calling application and tank ownership.

Never accept a Tracking token at Aquarium. Never trust actor claims from request bodies or headers. If token exchange fails, deny access without substituting unsigned context. Check client authentication, consent and configuration before implementation.

Asynchronous workers use managed identities and durable actor context separately. Keep bearer tokens out of persistent messages.

## Accepted asynchronous actor context

Under ID-13 in [ADR-009](decisions/adr-009.md), the server job establishes the actor, tank, operation and original inputs. The API checks access before saving the job and outbox entry together. Restrict command senders. Commands reference the authoritative job.

Workers authenticate with managed identities and read only their own jobs. Reject inconsistent references. Check current access and entitlements through Aquarium before protected work. Retry temporary failures without losing work. If access lapses, stop protected processing. Check result access separately.

Never persist customer bearer tokens. Message fields alone grant no owner access. Publishing a previously committed fact cannot authorize new protected processing.

## Accepted internal workload boundary

ID-14 in [ADR-009](decisions/adr-009.md) requires approved workload callers and permission for each worker operation. Check the actor, tank and action. Managed identities grant no general customer access. Aquarium checks current access and entitlements. Tracking supplies authorized history to Advisor in Stage 5.

Retain network restrictions and token checks. API-025 still uses customer OBO despite its internal URL. Exact contracts and grants remain open.

## Stage 2 identity configuration — accepted 21 October 2026

ID-15 approves three registrations in the dedicated customer tenant. They cover Parameter Pilot UI, Aquarium API and Tracking API. Each API checks its own audience. The delegated scopes are Aquarium.Read, Aquarium.Write, Tracking.Read and Tracking.Write. Setup determines full scope URIs and registration GUIDs.

Aquarium uniquely maps the validated tenant ID and object ID (tid + oid) to an internal user ID. Never match users across APIs by email or application-specific sub. Check required claims. Reject missing or untrusted identity context.

Only the approved Tracking application may use OBO for Aquarium panel validation. Require Aquarium.Read and an independent tank ownership check. Restrict the calling application in route policies. A scope alone does not approve all callers.

Tracking authenticates as a confidential client with a registered certificate. Store the Development private key in Key Vault. Local Tracking uses a separate local certificate outside source control. Never send a private key to the UI. Certificate authentication supplements the required delegated OBO token.

Select a supported library for secure certificate loading. Check private key permissions, credential rotation and both public certificate registrations.

Register explicit localhost redirects for authorized Local development. Register explicit Development redirects. Never invent deployment addresses or use wildcards. Defer Advisor registrations.

Setup and verification determine exact GUIDs, audiences, URIs, redirects, certificate references and supported implementation. These details require no new product choices. This decision created no registrations, certificates, grants or settings.

Authority: [ADR-009](decisions/adr-009.md).
