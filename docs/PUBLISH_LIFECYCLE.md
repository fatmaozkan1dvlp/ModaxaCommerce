# Durable publish lifecycle — internal engine

## Implemented
- `IPublishJobLifecycleService.TryClaimNextAsync` atomically changes a single queued job to Processing and its listing to Publishing inside one SQL Server transaction, issuing a unique lease ID.
- A lease expires after five minutes; only the original owner holding that lease may finalize an attempt before expiry.
- `CompleteClaimAsync` uses the lease ID as a fencing token, and saves job + listing status in one database transaction.
- `QuarantineExpiredClaimsAsync` moves a timed-out processing job to RequiresReview; it NEVER silently resends a remote create.
- Rejected creates are recorded as failures and not automatically retried. Accepted, malformed success, and unknown outcomes all require review.
- Pure state transition tests cover verified success, rejection, ambiguity and malformed results.

## Deliberately disabled
- **No BackgroundService is registered.** Neither the queue claim service nor the finalizer calls Shopier or any marketplace.
- No live remote POSTs, refresh token rotation or retry loop.
- No public HTTP endpoint can claim/complete jobs; only internal services have these methods.

## Mandatory before enabling the worker
- Integrate actual provider identity, OAuth account scopes, per-store credentials and refresh lifecycle.
- Implement durable request snapshots, per-attempt audit/outbox records, rate limits and seller/product identity reconciliation.
- SQL Server integration tests: two-worker simultaneous claim, cancellation vs claim, timeout vs success, lock conflicts, restart and rollback, tenant/store isolation.
- Implement heartbeat or a verified maximum provider timeout shorter than the lease; a stale leased remote create may still succeed after being quarantined. Such jobs must always require manual reconciliation.
- Test disaster recovery and backups; only after all acceptance tests should a background dispatcher be enabled.

## Schema
Migration `20261217173000_AddPublishJobLeases` adds nullable `LeaseId` and `LeaseExpiresAt` columns and an expiry query index. It never deletes existing jobs or listings.

Do not execute the migration on production without a backup and staging validation.
