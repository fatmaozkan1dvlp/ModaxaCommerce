# Durable publish jobs — v1 contract

## Model
- **Product**: catalog source, independent of platform.
- **ProductListing**: one store's listing, with composite tenant/store/product FK.
- **PublishJob**: durable create request and history row; stable **ClientRequestId** scopes retries to a specific Workspace + Store.
- Job status: Queued(0), Processing(1), Completed(2), Rejected(3), RequiresReview(4), Cancelled(5).
- An unresolved job (Queued/Processing/RequiresReview) blocks another active job for the same listing by SQL filtered unique index.
- The same (Workspace, Store, ClientRequestId) cannot produce two job rows.
- A composite FK links each job to exactly the designated Workspace, ProductListing, Product and Store.

## New API, JWT required
- POST /api/workspaces/{workspaceId}/stores/{storeId}/publish-jobs
  JSON: { "productId": "<guid>", "clientRequestId": "<new stable GUID>" }
  Success: 202 Accepted; same request ID and product ID returns original job.
- GET /api/workspaces/{workspaceId}/stores/{storeId}/publish-jobs
  Returns latest 100 jobs.
- GET /api/workspaces/{workspaceId}/stores/{storeId}/publish-jobs/{jobId}
- POST /api/workspaces/{workspaceId}/stores/{storeId}/publish-jobs/{jobId}/cancel
  Only queued jobs can be cancelled; local listing returns to Draft.

## Permissions and safety
- Queuing and cancelling require PublishProducts and ViewStores.
- Reading requires ViewProducts and ViewStores.
- Workspace and store ownership checked in SQL.
- Stores must have status Connected and IsActive.
- Provider must be registered and declare product-create support.
- The API does **not** call Shopier or any other marketplace; no background job dispatcher has been enabled.
- The current legacy direct-publish endpoint is still development-only, not the production scheduling path.
- The current 16 Shopier listings must not be automatically republished.

## Work not yet done
1. Build a separate background worker with atomic SQL claim/lease and per-store authorization.
2. Persist request snapshots and one or more attempt records with remote correlation IDs.
3. Enforce pre-send cancellation and post-send ambiguity handling; retry only when the remote outcome is certainly rejected and the provider contract permits.
4. Recover interrupted processing jobs by marking RequiresReview until remote verification; do not blindly retry.
5. Implement read-only remote reconciliation with strict store identity checks and optional operator confirmation.
6. Separate Product.Status from all marketplace Listing states and remove legacy Shopier fields after verified migration.
7. Add SQL Server integration tests for migration up/down, concurrent enqueue, stale claim, tenant isolation, atomic insert/cancel, and recovery.
8. Add explicit merchant quota, rate limiting, publish approval and observability.

**Do not run the queue worker until all recovery, OAuth and integration tests pass.**

## Database deployment
EF migration: `20261217132000_AddDurablePublishJobs`.
Review migration SQL before applying to a backed-up staging database. It adds one alternate key to ProductListings and creates the PublishJobs table. It does not modify the existing 16 listing rows.

Local checks:
```powershell
cd C:\Projects\ModaxaCommerce\backend
dotnet build -warnaserror
dotnet test --no-build
dotnet ef migrations has-pending-model-changes --project src/Modaxa.Infrastructure --startup-project src/Modaxa.API
dotnet ef migrations script 20261216185838_AddProductListings 20261217132000_AddDurablePublishJobs --project src/Modaxa.Infrastructure --startup-project src/Modaxa.API --output publishjobs-migration.sql
```

Apply `database update` only after reviewing the generated script and taking a backup.
