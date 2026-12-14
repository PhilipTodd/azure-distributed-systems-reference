# Authorized decisions — 2 November 2026

## Deploy PP Development service foundations

Owner instruction: “I do not understand the differences. I suggest we go ahead and attempt to deploy the PP resources using bicep. If the coming-soon website is disrupted I am not concerned.” The owner gave this instruction after the full authorized Development preview and an explanation of three website and domain Modify entries.

The owner authorized the existing PP Development main.bicep deployment through its established environment entry point with deployServiceFoundations=true. The scope includes two stopped, closed API identity hosts and two Free App Configuration stores. It also includes two Standard RBAC Key Vaults with proposed deletion protection, four read-role assignments and four publishing-policy children.

The owner accepted the website and domain differences in the preview, including possible interruption of the coming-soon site. This removed the requirement to resolve those differences before this deployment. It did not establish that the differences were harmless.

Preserve shared B1/platform resources, other products, service isolation and secret protection. Do not deploy feature code/images, start or expose APIs, grant broad access, create SQL/Cosmos users/containers or provision deferred workers. This instruction authorizes no Git commit, push, PR or merge. Record the deployment outcome and subsequent checks separately.

Outcome: deployment `pp-foundations-dev-20261102-1e43f0ac` Succeeded. Checks confirmed the resource settings and scoped read-role assignments. Shared B1 and pre-existing applications matched snapshots, and the website/default and both custom domains returned HTTPS 200.

Effective workload isolation and SQL/Cosmos access remain unverified. See [deployment evidence](../infrastructure/evidence/pp-foundations-deployment-2026-11-02.json).

## Stage 1 scoped SQL/Cosmos access

The owner instructed: “Proceed with step 1. Explain what is required and action if possible.” This followed the remaining Stage 1 item “Establish Aquarium SQL and Tracking Cosmos scoped access.” The owner separately selected “Use parameterpilot-tracking (Recommended)” when asked to approve that container in ReferenceProjects with /tankId and no dedicated throughput.

The owner authorized these actions. Create Aquarium’s isolated schema/security roles and a contained external user bound to the verified deployed API identity. Check permission boundaries with rolled-back synthetic probes. Deploy the PP-owned parameterpilot-tracking container and its custom container-scoped data role through the existing PP main.bicep. This work excludes domain tables, feature migrations, runtime activation, broad grants and shared capacity changes. Migration role membership and production table grants remain unset.

Outcome: SQL bootstrap applied and rerun successfully. Transactional probe CRUD and 14 denial/membership checks passed. All probe tables and grants rolled back.

Tracking deployment pp-tracking-access-20261102-b31e7904 Succeeded. Management inspection verified exact container scope and eight explicit metadata/CRUD/query/feed actions. BlastIQ container definition and shared 400 RU/s stayed unchanged.

Actual managed-identity authentication/SDK isolation tests remain pending. See [scoped-access runbook](../infrastructure/scoped-data-access.md).
