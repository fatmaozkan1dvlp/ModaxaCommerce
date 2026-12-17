# OAuth flow and credential lifecycle (mock-tested)

This module provides a provider-neutral authorization code orchestration service.

* An authenticated user may start an OAuth flow only via the existing tenant/store-bound state service.
* The provider must be configured before generating a redirect URI. The current Shopier gateway intentionally returns `IsConfigured = false` until the app is registered.
* The callback consumes a short-lived state exactly once, even if Shopier denies authorization.
* The authorization code is exchanged server-to-server by the registered provider gateway, and the seller identity must be verified with the obtained access token **before** encrypted credentials are persisted.
* Mock gateway unit tests cover successful completion, explicit denial, missing code, unverifiable seller, replay and absence of app configuration.
* A store disconnect API deletes local credentials, cancels only queued jobs, blocks ambiguous/in-flight jobs, and sets the store status to Disconnected. It does not revoke Shopier tokens remotely.
* The store-scoped client factory and legacy PAT guard reject Disconnected stores. Disconnection therefore blocks PAT fallback for the legacy development store.

## Still gated / not implemented

- Real Shopier authorization, token and seller identity HTTP adapter: requires the developer app registration and verified request/response contracts.
- HTTPS callback controller and browser redirect endpoints: will be wired only once the registered redirect URI is known.
- Automatic token refresh, rotation, remote revoke, scope validation and lifecycle tests against Shopier.
- SQL Server integration tests of concurrent disconnect versus queue writes, and OAuth state replay.
- The separate publishing worker is disabled. No remote products will be published by OAuth flow code.

**No new database migration is required for this module.** The previous migration `AddStoreOAuthAttempts` must already be applied.
