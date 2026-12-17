# ModaxaCommerce — Release readiness

## Current supported configuration
- Development only: a single explicitly configured Shopier workspace and store using the legacy PAT.
- Other marketplace enum values do not imply working integrations.
- `ProductListings` is the target marketplace state; legacy `Products.Shopier*` and `Product.Status` fields remain for compatibility.
- Do not expose the legacy Shopier publisher to paying merchants or deploy with a shared/global token.
- The 16 existing Shopier listings were migrated manually into `ProductListings`; verify count on every deployment.
- Do not repeat ambiguous remote create requests. Use read-only remote lookup + explicit manual reconciliation.

## Completed in this branch
- Tenant-scoped listing GET routes, authenticated and permission checked.
- Development-only manual reconciliation with title/price/currency checks, remote read and single local save.
- Database-unique-index 409 handling for concurrent listing inserts.
- Removal of in-process publish semaphore; unique index is the cross-process duplicate-create gate for the same product+store.
- Windows CI build with warnings-as-errors and test run.
- Unit tests for candidate matching.

## Still required before external beta
1. Run CI green and integration tests against an isolated SQL Server with synthetic data.
2. Add durable publish attempt / outbox table, operation IDs, crash/restart recovery and reconciliation UX.
3. Make `ProductListings` authoritative; split catalog from marketplace fields, migrate data with backup and rollback.
4. Build full OAuth2 per-store connect/callback/refresh/revoke, encrypted refresh tokens, CSRF state, and store ownership verification.
5. Strict credential isolation and key persistence suitable for production (Azure Key Vault or equivalent).
6. Durable per-store queue, rate-limit and retry classifications, job progress, dead-letter and idempotency.
7. Product import pipeline, media storage, review UI, frontend, entitlement/quota/billing.
8. Real audit logs, privacy/security review, monitoring, backups, restoration drills, CI staging and deployment.
9. Automated concurrency, tenant-negative, OAuth failure/replay and publish-crash integration tests.

## Critical constraints
- GitHub Actions running tests without SQL Server cannot certify the database and API integration behavior.
- Identical titles/prices are not proof that a remote listing came from a specific create request. Manual reconciliation requires careful operator confirmation.
- The `Product.Status` field remains coupled to `ProductListing.Status` in the legacy pipeline, and single catalog product -> multiple stores is not supported by that pipeline.
- A `Published` response is not safe to assume if the local save later fails; verify remotely instead of retrying.

## Local validation
```powershell
cd C:\Projects\ModaxaCommerce\backend
dotnet build -warnaserror
dotnet test --no-build
dotnet ef migrations has-pending-model-changes --project src/Modaxa.Infrastructure --startup-project src/Modaxa.API
```

Do not run tests that create live Shopier products without deliberate approval.
