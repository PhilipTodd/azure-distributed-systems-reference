# Dynamic flows and consistency

Version: 0.4 | Date: 20 October 2026 | Status: Proposed

## Record panel

1. The single-page application (SPA) gets an API access token. Azure API Management (APIM) and Tracking each validate it.
2. Tracking calls Aquarium once for the panel with all definition IDs, revisions and trusted tank and actor context. Aquarium checks tank access and returns the selected active definitions, revisions, units and validation rules.
3. Tracking applies the trusted rules and ignores browser descriptions. It checks idempotency within the relevant scope under the existing replay rules. For stale revisions, it explains how to refresh. If validation fails, remains incomplete or Aquarium becomes unavailable, Tracking saves neither the panel nor the outbox entry. The user interface (UI) preserves input for retry.
4. Tracking commits the panel, idempotency record and outbox event in one Cosmos transaction within one container and partition.
5. Tracking returns 201 only after durable commit.
6. A timer or change feed starts the relay in Tracking Async Worker. The relay reads the durable outbox and publishes through the single namespace. It does not depend on its own unpublished message. Subscribers detect duplicates by event ID.

Committed data survives a broker outage. Reads can show changes before asynchronous consumers process them.

## View trends

1. Check ownership.
2. Query Tracking by tank, parameter and time with bounded cursor pagination.
3. Return units, qualifiers and gaps explicitly.

Optional maintenance overlays use effective time. They do not establish causation.

## Advice

1. Check owner, entitlement and quota.
2. Reserve usage, save the job and write the outbox command in one transaction.
3. After commit, return 202 with the status Location.
4. The relay in Advisor Async Worker publishes the durable GenerateAdvice command.
5. A separate advice function receives the command and gets a time-limited lease.
6. The function checks access again before collecting versioned context.
7. It saves a snapshot of the actual submitted parameters in PostgreSQL.
8. It uses pgvector to retrieve approved passages and embeddings from the same Advisor PostgreSQL instance.
9. It calls Foundry without photo context.
10. It validates the output before saving the terminal state.
11. Settle or release quota under the approved policy.
12. Check access before returning the protected result.

Duplicate jobs must never create duplicate stored results. External inference can run more than once. A provider may charge for a request that times out even if the application retries.

## Photos — accepted upload and processing route

1. The UI checks the file size and explains why it rejects files above 5,242,880 bytes.
2. The browser sends the binary through APIM to Tracking with authentication and idempotency. The flow requires neither a browser Blob shared access signature (SAS) nor a separate completion call.
3. Tracking checks tank and event access. It rejects excessive declared sizes early. It counts bytes in a bounded stream even if the length is absent or misleading. Overflow returns 413.
4. Tracking buffers at most the file limit plus one byte to detect overflow. Multipart limits allow separate bounded overhead. Tracking never writes an oversized original to Blob.
5. Tracking saves the complete original privately within the size limit. It then records Uploaded metadata and processing work durably. Blob and Cosmos writes cannot commit atomically. Tracking reconciles inconsistencies and uses reliable publication under the approved event design.
6. Tracking returns 202 and a status Location only after upload and durable work registration. The API receipt replaces the browser completion notice.
7. The photo function in Tracking Async Worker validates, scans and decodes the original. It respects orientation and creates a cropped 400 x 400 WebP thumbnail and a padded 1200 x 800 WebP hero. It removes metadata from both derivatives.
8. Tracking retains the original for reprocessing. It marks the photo Ready only after both derivatives and their metadata reach durable storage. Invalid input becomes Rejected. Transient failures permit retry.
9. The UI queries status. The future gallery displays thumbnails and opens the corresponding hero image on selection.

Reconcile abandoned temporary data, orphan originals and partial derivatives. Duplicate notifications must have no additional effect. Blob events can help reconciliation but cannot prove upload registration or authorization on their own. Source formats, pixel limits, compression quality, crop alignment, padding color and upscaling remain open.

## Historic advice — accepted UX

List requests and results with stable cursor pagination. When the user selects a result, check ownership again. Return the advice and original parameter snapshot from PostgreSQL. Later corrections leave the snapshot intact. Photos never enter the request context.

## Subscription and accounting

1. Validate the provider webhook.
2. Use durable records to detect duplicates.
3. If event order is unclear, reconcile the provider state.
4. Update entitlement and outbox records in one transaction.

Xero synchronization runs as recoverable background work. It uses external references, retries, duplicate detection and visible reconciliation status. A browser return from checkout never grants access.

## Accepted tank/maintenance/observation write semantics

Aquarium commits tank changes and the local outbox together in SQL before reporting success. Aquarium Async Worker publishes later. Tracking follows the same synchronous pattern in Cosmos for maintenance and observations. These writes do not wait for a queue.

Services send diagnostics directly outside the business event flow. See the [async architecture](asynchronous-processing.md).
