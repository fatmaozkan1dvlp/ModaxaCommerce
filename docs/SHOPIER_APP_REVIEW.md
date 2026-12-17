# Shopier app review preparation — ModaxaCommerce

Official references checked on 17 December 2026:
- https://developer.shopier.com/docs/overview
- https://developer.shopier.com/docs/pats-and-apps
- https://developer.shopier.com/docs/oauth-20-flow
- https://developer.shopier.com/docs/introduction-to-app-reviews
- https://developer.shopier.com/docs/submitting-your-app-for-review
- https://developer.shopier.com/page/api-license-agreement

## Platform requirements (from Shopier official guidance)
1. Create a Shopier seller account and enable developer mode before creating an app.
2. Decide on **listed** (Shopier App Store) or **unlisted** (installed from the developer site). **Both** kinds of apps are subject to Shopier review.
3. An app uses OAuth 2.0 **Authorization Code**: seller grants explicit permissions, Shopier redirects with a code, server exchanges code for access and refresh tokens; store tokens securely.
4. A personal access token is for a seller's **own account** and **development/testing**. Do not ask merchants to share PATs, and do not deploy the development-only global PAT publisher for paying users.
5. Finish and test the app, prepare requested app information and introduction, then submit from Developer > My Apps; Shopier may ask for additional information before approval.
6. Handle personal data with appropriate privacy, access controls, logging, retention and deletion under applicable requirements, including KVKK.

## ModaxaCommerce acceptance gates (implementation requirements)
- [ ] Register a Shopier app, obtain its approved client identifiers, configured redirect URI, scopes and authoritative authorization/token endpoints.
- [ ] Use secure, unpredictable, single-use, short-lived OAuth state bound to workspace, store and the authorized user.
- [ ] Ensure redirect URI exactly matches the registered value; callback processes code server-side and validates state, replay, expiry, tenant/store ownership.
- [ ] Prove the grant maps to the correct seller using Shopier-authorized account data.
- [ ] Encrypt access/refresh credentials per WorkspaceId + StoreId; do not expose tokens to browsers, logs, source code or job payloads.
- [ ] Implement safe refresh token rotation with rowversion concurrency, disconnect/revoke, permission/scope changes and expired-grant handling.
- [ ] Make every provider request use the **specific store's** credential, rather than global HttpClient authorization.
- [ ] Restrict endpoints to authenticated workspace members and appropriate permissions.
- [ ] Verify Shopier's product-create permission, media behavior, request limits, webhooks and failure response semantics from the currently approved app reference.
- [ ] Include installer/uninstaller flows, privacy policy, support details and reproducible reviewer test credentials/instructions (never real production passwords).
- [ ] Run seller permission, authorization denied, invalid state, replay, revoked token, wrong store, and rate-limit acceptance tests.
- [ ] Submit for Shopier review after full app functionality is tested; do not claim approval before Shopier grants it.

These checkboxes are deliberately uncompleted. OAuth endpoint URLs, scopes, app review requirements and API semantics must be verified from the live app registration before coding provider-specific authentication.
