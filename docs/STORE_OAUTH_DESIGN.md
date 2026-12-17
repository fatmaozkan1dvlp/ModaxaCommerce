# Store-scoped Shopier authentication foundation

## Implemented

- `ShopierMarketplaceProvider` resolves a fresh logical HTTP client for the given `MarketplaceStoreContext`.
- The resolver verifies `WorkspaceId`, `StoreId`, provider and active store before decrypting any credentials.
- Encrypted access tokens are bound to workspace, store and field purpose via Data Protection.
- Expired or unversioned StoreCredential access tokens fail closed; there is no hidden fallback to shared PAT.
- A missing StoreCredential may use the legacy PAT only in Development and only for the explicitly configured legacy workspace and store.
- Per-store HttpClient authorization headers are not shared. HTTP redirects are disabled for credentialed requests to avoid forwarding tokens.
- `IStoreOAuthCredentialWriter` can atomically persist a grant **after** the caller has verified the seller identity; there is deliberately no public endpoint to inject tokens.
- Unit tests check tenant, store, expiry and seller-binding invariants.

## Added: durable OAuth CSRF state

- 256-bit random Base64URL state tokens; only SHA-256 hashes are persisted in StoreOAuthAttempts.
- Ten-minute expiry, workspace/store/user/provider binding and authenticated ManageStores permission checks.
- Atomic conditional SQL update consumes a state once; concurrent/replayed callbacks fail closed.
- The initiating user’s permission and linked store status are checked again at consumption.
- No public authorization or callback endpoint is enabled yet; this groundwork is internal-only.

## Not yet implemented — do not claim production readiness

1. Shopier OAuth app registration, client id/secret and exact registered redirect URI.
2. Wire the tested durable OAuth CSRF state engine to the Shopier authorization redirect and callback.
3. Server-side Authorization Code exchange and refresh/revoke with explicit, official Shopier endpoint contracts.
4. Verification of seller identity from the authenticated Shopier owner endpoint **before** saving credentials.
5. Safe distributed refresh locking, rate limits, and audit events; access-token expiry currently blocks calls until renewal.
6. Permission/scope verification (e.g., products create) and interrupted worker recovery.
7. Persist Data Protection keyring with secure at-rest encryption and key rotation across all production instances.

Official Shopier guidance: https://developer.shopier.com/docs/oauth-20-flow

## Security

Never commit client secrets or actual OAuth credentials. Never log access/refresh tokens or authorization codes. The legacy PAT path is not a multi-tenant production integration. Shopier's application registration and review are separate steps.
