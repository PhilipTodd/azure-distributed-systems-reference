# Development customer identity setup — Stage 1 Step 4

Date: 3 November 2026. Status: Step 4 verified for its Stage 1 scope. Customer tenant, three registrations/delegated consent, email-passcode user flow and two public OBO credentials configured.

Twelve real customer-token/Local OBO checks and six actual Tracking certificate-loading checks passed. The owner confirmed sign-out, a second customer account switch and successful verification. Runtime cleanup verified and the Local test server stopped. This is distinct from the completed Step 3 workforce deployment identities.

## Authority and boundaries

The owner instructed the agent to proceed after reviewing the Step 4 work split and dedicated customer tenant. The owner later confirmed that work could continue.

ADR-009/ID-15 specifies a dedicated customer tenant and registrations for the UI, Aquarium and Tracking. It covers read and write scopes per service, tid + oid mapping and certificate authentication for Tracking OBO.

This instruction excludes Advisor and worker identities, social federation, mandatory customer MFA and paid add-ons. It also excludes workforce access changes and product features.

The review used the authoritative Structurizr source and ADR-009. It proposes no change to service ownership or the architecture model. Customer identities authenticate people. API managed identities authenticate Azure resource access. GitHub OIDC identities handle delivery.

## Verified inventory and resource-provider issue

- Current directory: workforce `ausdatatech.com.au`, tenant `f4fcd45c-104f-4dd3-b7bf-3475e83ce097`, type AAD. Owner is a Global Administrator.
- Azure management tenant enumeration and the signed-in Entra portal both returned that one workforce tenant. Linked CIAM directory listing on subscription `9671ac36-9800-451a-b283-35ea87f8b419` was empty. These checks establish only the access available to this session, not all tenants in existence.
- The approved setup registered Microsoft.AzureActiveDirectory after the initial check found no registration. The availability check for `parameterpilotdev` in AU returned true.
- Intended customer directory display name: `Parameter Pilot Development Customers`. Subdomain `parameterpilotdev`. Existing billing resource group `rg-parameterpilot-dev` and Visual Studio Professional subscription.
- The setup uses Base/A0, country AU and Go-Local false. It excludes paid residency, SMS and M2M options. The core offer includes a first-50,000-MAU free tier for monthly active users. Do not assume trial tenancy or free add-ons. Check linked billing before estimating incremental charges.
- Initial resource provider preflight rejected the published Standard/A0 example and required Base/A0. For AU it required isGoLocalTenant to be explicitly supplied. Asia Pacific/Australia labels were then rejected while asking for Australia, including the contradictory message `Cannot create resource with location: 'Australia'. Please use location: 'Australia'`. Both advertised 2023 and 2025 APIs failed with those labels. These failed attempts were previews only and created nothing.
- The owner created the External tenant through the portal with Go-Local No and completed administrator Authenticator enrollment. Actual link read-back showed resource name `parameterpilotdev.onmicrosoft.com`, location `Global`, Base/A0, AU and MAU billing. Tenant ID is `0e9365ce-9928-49a0-a455-73c5ad29cf34` and Graph verified its CIAM directory type/domain. The owner need not supply that ID again.
- The Bicep definition matches the observed Global/FQDN resource and sets Go-Local explicitly to false. The next preview passed with only PP ownership-tag additions, and `pp-customer-identity-dev-20261103` Succeeded through the existing main entry point. The saved customer switch remains false. [Tenant/link evidence](evidence/customer-tenant-2026-11-03.json).

The module uses the provider-advertised 2025-08-01-preview API, for which the installed Bicep compiler lacks resource types (BCP081 warning). The older schema omits the provider-required Go-Local field (BCP037 warning). Warnings are not hidden or treated as proof of compatibility. Offline explicit scope/SKU/flag checks complement compilation. Azure validation/deployment now passed for the actual Global/FQDN definition.

## Portal handoff

The owner signed into the opened Entra in-app browser. The agent verified the workforce directory and reached Manage tenants > Create > tenant-type selection. Browser control failed temporarily with `browser.user is unavailable`. A subsequent browser runtime reset recovered it. While control was unavailable, the owner created the requested tenant.

The agent verified the portal's summary and success page, then Azure/Graph read-back. The owner also completed new-tenant administrator Authenticator enrolment. Administrator protections stayed active.

For recovery/reproduction, retain the observed Global resource label and full domain, country AU, Base/A0 and Go-Local false. Do not substitute a workforce/B2C directory, use another country, or buy Go-Local as a workaround. Do not recreate the existing customer directory merely because its saved deployment switch is false.

## Registrations and sign-in flow

Environment input: `infra/bicep/environments/dev/customer-identity.json`. Bootstrap: `scripts/bootstrap-customer-identity.py`, default plan-only. Applying requires --tenant <verified-customer-tenant-id> --apply and the appropriate authenticated customer-tenant administrative session.

The script refuses the known workforce tenant. It checks the customer directory's CIAM type and domain. It stops on ambiguous or unrecorded existing objects. It saves only nonsecret IDs and reads registrations back to check the configuration.

| Registration | Intended configuration |
| --- | --- |
| Parameter Pilot UI Dev | SPA authorization code + PKCE. Implicit access/ID-token flows disabled. Delegated Aquarium.Read/Write and Tracking.Read/Write. |
| Parameter Pilot Aquarium API Dev | v2 tokens, own client-ID audience, api://<client-id> identifier URI and Aquarium.Read/Aquarium.Write. |
| Parameter Pilot Tracking API Dev | v2 tokens, own client-ID audience, Tracking.Read/Tracking.Write. Downstream delegated Aquarium.Read only. Certificate confidential-client authentication remains pending. |

The approved Local and Development addresses are http://localhost:4200, https://parameterpilot.com and https://www.parameterpilot.com. Registration excludes wildcards and invented hosts. The existing coming-soon site remains unchanged. Callback registration alone does not implement client handlers, MSAL callbacks or sign-out.

Graph readback confirmed the exact audiences, scopes, callbacks and delegated consent. The bootstrap saves scope definitions before preauthorization references the IDs. The [registration evidence](evidence/customer-registrations-2026-11-03.json) and nonsecret Local example list actual IDs and URIs.

The CLI Graph token cannot read identity providers (403: missing IdentityProvider.Read.All/ReadWrite.All). The CLI received no broader permission. The existing portal session created `PP_Dev_SignUpSignIn`. The check confirmed Email One Time Passcode and Email Address only. The flow included only Parameter Pilot UI Dev (`fc5f67a2-e6a2-4e3f-a49b-2b2410a6060b`). Portal read-back verified that association.

The script's user-flow phase is available only for an already appropriately authorized Graph session. It must not silently elevate the CLI. Customer sign-up does not use workforce B2B invitations or social/Microsoft federation. Customer MFA deferral under ADR-009 does not authorize weakening administrator protections.

Consent and preauthorization alone cannot enforce caller restrictions. For panel validation, Aquarium must check the approved Tracking azp/client ID, Aquarium.Read and tank ownership independently. Never commit or log bearer tokens, authorization codes, private keys or passcodes.

## Certificates and verification

`scripts/bootstrap-obo-certificates.py --apply` created the Development certificate `tracking-obo-dev` in the existing vault `kv-adt-tracking-dev`. The self-signed RSA3072 certificate supports client authentication and has a 12-month validity period. The vault generated the Development private key. Windows CurrentUser/My holds the separate Local certificate with a non-exportable CNG private key. The Local key never left that store.

Tracking registration included only two public certificates and no client secrets. Credential readback passed. Cleanup removed the temporary owner Certificates Officer grant. An independent check confirmed its absence. [Certificate metadata](evidence/obo-certificates-2026-11-03.json) contains only public certificates and identifiers.

The local helper explicitly loads Windows certificate modules in a noninteractive child session. This fixed the missing Cert: provider. Key Vault returns an operation when it creates a certificate. The coordinator then reads the public certificate bundle. Interrupted setup can reuse recorded/existing keys without exporting private material.

Operators control rotation. Automatic renewal remains off.

1. Create a new public credential.
2. Register it alongside the old credential.
3. Update the exact Development secret version and reference or the Local thumbprint.
4. Restart the affected app.
5. Check OBO.
6. Revoke the old registration explicitly.

Overlap and restart alone cannot prove that all active connections changed. Include expiry and renewal monitoring and runtime startup handling in Step 7 and application implementation.

`tests/Stage1.IdentityProbe` runs a minimal Local MSAL Browser/.NET client at the registered http://localhost:4200 callback. Its build passed. NuGet and npm audits found no known vulnerabilities. The owner created a customer account with a personal email and entered the emailed passcode to sign in.

Twelve checks passed with real tokens. They covered both signed API tokens, audiences, issuer, scopes and stable tid + oid across APIs. They confirmed the approved UI scope set. They rejected invalid audiences, an incorrect issuer and a modified signature.

Tracking OBO used certificate authentication, preserved the actor and narrowed access to Aquarium.Read. The Local write probe returned HTTP 403 for that read-only token and 204 for a fully consented UI token. The checks rejected an assertion for the wrong audience and downstream Write without consent.

See [actual results](evidence/customer-identity-verification-2026-11-03.json). The checks never display, log or save tokens in evidence. Full ownership and domain checks belong to application implementation. Do not invent Stage 1 tables or APIs for them.

The initial verifier incorrectly expected a request for Tracking.Read to return a read-only token. The UI already had Read/Write consent. Microsoft documents that tokens can include scopes from earlier consent. The [initial result](evidence/customer-identity-verification-initial-2026-11-03.json) retains the failure.

The corrected verifier used the actual downstream Read-only token for a Local HTTP scope check with a positive control. This confirmed write denial without changes to consent or weaker validation. See [scope behavior](https://learn.microsoft.com/en-us/entra/msal/javascript/browser/resources-and-scopes). The Local UI now explains sign-in prerequisites and shows progress and timeouts when Check is unavailable.

The Tracking probe passed six checks with its existing system identity and Secrets User grant. The checks covered identity, own-vault certificate access, temporary private key loading, registered thumbprint, signing and challenge validation, and cross-vault denial. Certificate mode made no SQL or Cosmos calls.

Cleanup removed temporary registry access, restored original conditions and closed and disabled the host. [Runtime certificate evidence](evidence/obo-runtime-certificate-verification-2026-11-03.json) confirms Development private key loading. Local OBO used its separate certificate. Full product requests still need application and hosting checks.

Nine plan tests passed. They included workforce refusal before token acquisition, callback wildcard, social login, downstream-write, extra-service and extra-scope rejection. Five compiled-template mutations reject paid Go-Local, premium SKU, B2C substitution, a weakened environment gate and an enabled saved creation switch. Bicep adoption succeeded with the noted schema warning.

The owner confirmed all 12 corrected interactive checks passed, matching the saved evidence, then confirmed sign-out, second-account switching and verification succeeded. The agent stopped the Local test server afterward. This does not claim full product session/UI behavior, per-tank ownership enforcement or APIM/production security testing from the minimal verifier.

**Sources**

- [External tenant creation](https://learn.microsoft.com/en-us/entra/external-id/customers/how-to-create-external-tenant-portal)
- [pricing/billing](https://learn.microsoft.com/en-us/entra/external-id/external-identities-pricing)
- [data residency/Go-Local](https://learn.microsoft.com/en-us/entra/fundamentals/data-residency)
- [Graph user flows](https://learn.microsoft.com/en-us/graph/api/identitycontainer-post-authenticationeventsflows?view=graph-rest-1.0)
- [supported External ID flows](https://learn.microsoft.com/en-us/entra/external-id/customers/concept-supported-features-customers)
