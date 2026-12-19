# Opt-in SQL Server publish lifecycle integration test

The existing GitHub Actions build runs unit tests and checks EF migration model drift, but it does not demonstrate multi-worker SQL correctness by itself.

This branch adds an **opt-in real SQL Server integration test** that:
- creates a unique disposable database named `ModaxaLifecycleTest_<random GUID>`,
- runs all EF migrations,
- seeds a synthetic workspace, store, product, listing and job,
- attempts to claim the same queued job concurrently from two DbContexts,
- checks that only one claim succeeds,
- artificially expires the lease and verifies recovery moves job and listing to RequiresReview (never requeues),
- verifies the attempt count remains one and no remote product was created,
- drops only that automatically generated test database.

The test **does not call Shopier or any other provider**.

To run locally, use a **SQL Server instance dedicated to tests**. The account must have CREATE/DROP DATABASE permission. Never supply an existing production database connection string or credentials to a public issue, chat or repository.

In PowerShell, first set `MODAXA_TEST_SQLSERVER_CONNECTION` in your local environment (do not commit it), then from `backend` run:

```powershell
dotnet test --no-build
```

If the variable is absent, the integration test is marked skipped, not falsely represented as passing. The default CI therefore still needs an actual SQL Server service/container for end-to-end SQL verification prior to commercial release.

## Additional safety test gates
- cancellation-vs-claim, lease-complete-vs-timeout races;
- SQL deadlock handling and audited operation snapshots;
- fake marketplace create success, rejection and ambiguous result service orchestration;
- real Shopier OAuth and sandbox/staging verification.
