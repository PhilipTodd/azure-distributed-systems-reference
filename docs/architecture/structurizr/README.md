# Parameter Pilot architecture in Structurizr

The Structurizr domain-specific language (DSL) files in this directory define the authoritative C4 architecture model for Parameter Pilot. Start with [workspace.dsl](workspace.dsl). The [architecture decision record (ADR) catalog](../decisions/README.md) lists the status and scope of each decision.

The model describes the intended architecture. It does not confirm deployment or grant approval for other proposals.

## Run locally

1. From the repository root, start Structurizr Lite with the model directory mounted.

   ```powershell
   docker run -it --rm -p 8080:8080 -v "C:\Git\azure-distributed-systems-reference\docs\architecture\structurizr:/usr/local/structurizr" structurizr/lite
   ```

2. Open [Structurizr Lite](http://localhost:8080/) in a browser.

Structurizr Lite needs internet access to load the Microsoft Azure 2021 theme and icons. Azure resource tags in `model/systems.dsl` and `model/deployment.azure.dsl` select the icons. The rules in `views/styles.dsl` style the logical application elements.

## Refresh the workspace and exports

1. After a DSL change, reload Structurizr Lite to regenerate `workspace.json`.
2. Before publishing static diagrams, regenerate the Scalable Vector Graphics (SVG) exports separately.

The worker update left `workspace.json` unchanged. During the service view update on 20 October 2026, Structurizr Lite parsed the DSL and regenerated the file. The existing SVG exports predate those changes. See [C4 export status](../c4.md).

## Views

[View definitions](views/views.dsl) group the model into these views.

- System context (`SystemContext`)
- Aquarium, Tracking and Advisor containers (`AquariumContainers`, `TrackingContainers`, `AdvisorContainers`)
- Customer sign-in and tank access (`CustomerIdentity`)
- Tank creation, measurement recording and the advice request lifecycle (`AquariumOutbox`, `TrackingOutbox`, `AdvisorOutbox`)
- Measurement entry and trends (`RecordParameter`, `TrendAnalysis`)
- Maintenance advice and historical advice with submitted parameters (`MaintenanceAdvice`, `AdviceHistory`)
- Photo upload and WebP processing (`PhotoUpload`)
- Azure deployment

## Model structure

The DSL grammar requires external systems at the workspace model level. Declare Microsoft Entra External ID and Stripe outside the Parameter Pilot software system.

### Service views and workers

On 20 October 2026, three service views replaced the combined container view. Each view uses the same model elements and Service Bus namespace. Each shows neighboring application programming interfaces (APIs) as dependencies but omits their stores and workers. These views also omit observability.

Each service owns one asynchronous worker and a local outbox relay. Core writes commit synchronously. Services access other services through scoped owner APIs. Advisor processes advice requests asynchronously. Tracking processes photos asynchronously in its own worker. One Service Bus namespace supplies separate queues and subscriptions.

Each outbox consists of records in its service database. It needs no separate deployment. Container descriptions identify the local transaction and relay. The three outbox views show the atomic commit, response, relay, broker acceptance and dispatch record. A failure between sending a message and recording dispatch can cause duplicate publication. Use stable message IDs and idempotent consumers.

See the [asynchronous processing design](../asynchronous-processing.md) and [20 October approval](../../engineering/authorised-decisions-2026-10-20.md).

### Advice and photos

The [19 October 2026 decision record](../../engineering/authorised-decisions-2026-10-19.md) covers these changes.

- Advisor uses PostgreSQL with pgvector for storage and retrieval. Advice history preserves snapshots of submitted parameters.
- Tracking enforces the 5 MiB upload limit before it stores the original photo. Its worker creates WebP derivatives.

### Measurement panels

Under [ADR-023](../decisions/adr-023.md), the user interface reads the selected definitions from Aquarium. Server validation runs independently of browser checks. In `RecordParameter` and `TrackingOutbox`, Tracking requests eligibility, definitions and rules from Aquarium in one batch. If a revision is stale or Aquarium fails, Tracking saves neither the panel nor the outbox entry.

### Shared data

[ADR-005](../decisions/adr-005.md) and [ADR-024](../decisions/adr-024.md) define partitioning and ownership. The platform owns both databases.

- Aquarium SQL Schema represents application data in the shared SQL database `ReferenceProjectsDb`.
- Tracking History Store represents Tracking containers in the shared Cosmos database `ReferenceProjects`. Tracking uses `/tankId` as the partition key. An atomic write requires state and outbox records in the same container and partition.

### Customer identity

`CustomerIdentity` shows the web application connecting to Microsoft Entra External ID. The customer flow uses Proof Key for Code Exchange (PKCE) to get an API access token. Azure API Management (APIM) and each receiving API validate the token independently. Aquarium maps customer identities to internal users and controls tank access. If authorization fails, the service denies access.

The original view left delegation details open. The view does not configure tenants, applications or roles. See [ADR-009](../decisions/adr-009.md) for the decisions on delegation and worker authorization.

### Development hosting

The [deployment model](model/deployment.azure.dsl) groups shared hosting, messaging and monitoring under Shared Development Platform. The platform hosts APIM, SQL, Cosmos DB, Blob Storage and PostgreSQL. Separate API apps and worker functions share the existing Linux App Service Plan. Azure Static Web Apps hosts Angular.

Check runtime compatibility, capacity and Always On support before deployment. Backend restrictions depend on verified APIM and workload addresses. Initial Development excludes Front Door and its web application firewall.

[ADR-027](../decisions/adr-027.md) and [ADR-031](../decisions/adr-031.md) cover configuration and secrets outside the container views.

### Technology labels

[System definitions](model/systems.dsl) specify ASP.NET Core 10 and C# 14 for APIs. The web application uses Angular 22 with strict TypeScript. Workers use isolated .NET 10 Functions.

[ADR-028](../decisions/adr-028.md) selects the Cosmos DB software development kit (SDK) directly in Tracking Infrastructure. Relational services use Entity Framework Core 10. Exact versions, providers and host support still need checks. The label update installed no projects or dependencies.
