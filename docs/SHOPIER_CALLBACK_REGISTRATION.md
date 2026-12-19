# Shopier OAuth callback and developer-app registration

## What is ready
The backend contains a stable **path** for Shopier's Authorization Code callback:

`GET /api/integrations/shopier/oauth/callback`

The frontend is not required for the callback: the authorization code must be exchanged by the backend, not by a browser SPA. When a user initiates the connect flow, the authenticated API endpoint is:

`POST /api/workspaces/{workspaceId}/stores/{storeId}/oauth/shopier/begin`

This endpoint requires a JWT, uses the existing permission-checked single-use state service and returns a provider authorization URL only if the Shopier app is configured. The callback is anonymous because Shopier does not send a Modaxa JWT, but requires a valid unexpired state. It neither trusts an externally supplied workspace/store ID nor returns tokens, codes or the state in the response.

Rate limiting and no-store/no-referrer headers are applied. The Shopier adapter is **deliberately unconfigured**; real connections are not possible yet.

## Which Redirect URI should we register?

The final Redirect URI must be an **absolute public HTTPS URL**, using the backend's own confirmed deployment hostname, followed by the fixed callback path, for example:

`https://api.YOUR-REAL-DOMAIN.example/api/integrations/shopier/oauth/callback`

This is a template, **not an address to register**. Do not register it literally. Do not invent a production domain or use a private laptop address. Use the exact public URL that your deployed API answers over HTTPS; verify Shopier's app configuration accepts that URI before submitting the app.

The React frontend can be deployed later to a separate origin. It does not decide the callback URL. The post-install UI handoff and redirect page are still pending.

## Remaining release gates
- Provision a real API HTTPS hostname and a staging environment.
- Create Shopier developer application with the chosen callback URI and required least-privilege scopes.
- Configure secure client credentials and exact Shopier authorization/token URLs as confirmed by the registered app and official contract.
- Implement real Shopier OAuth gateway token exchange, authenticated owner verification, refreshing/rotating tokens, disconnect/revocation handling.
- Add real integration tests for state replay, OAuth denial, token refresh races and Shopier scope/permission checking.
- Ensure access logs, reverse proxies, monitoring and analytics **never record the callback's full query string** (which contains an authorization code).
- Use protected storage for Data Protection keys across all production instances; do not commit secrets.

No new EF migration is needed for this callback route.

Official Shopier reference: https://developer.shopier.com/docs/oauth-20-flow
