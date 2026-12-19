# ModaxaCommerce — staging HTTPS API

**Staging only. Not production-ready or Shopier-approved.**

## Deployment

Render supports Docker deployments from GitHub. Use `render.yaml` (Blueprint) or create a Docker Web Service from the branch `feature/staging-deployment-foundation`, using repo-root Dockerfile and context.

Provision a **separate hosted staging SQL Server or Azure SQL**. Your SQL Server Docker container on your laptop will not be directly reachable by Render. Do not expose your laptop's TCP 1433 to the internet.

Set these private Render environment variables in its dashboard:
- `ConnectionStrings__DefaultConnection`: staging SQL Server connection, encrypted transport and least-privilege account.
- `Jwt__SecretKey`: **new** cryptographically random Base64 32-byte minimum secret, not your local development secret.
- `Jwt__Issuer` = `ModaxaCommerce.API`
- `Jwt__Audience` = `ModaxaCommerce.Client`
- `ASPNETCORE_ENVIRONMENT` = `Staging`
- `ASPNETCORE_HTTP_PORTS` = `10000`
- `Security__DataProtectionKeyDirectory` = `/var/modaxa-keys`

Attach persistent Render disk at `/var/modaxa-keys` writable by the non-root container user (APP_UID). If this is not writable, deployment will not have durable credential encryption; fix volume permissions before authenticating any users.

**Only synthetic/fake tokens should be used in staging.** Linux file-system Data Protection keys are unencrypted at rest unless configured with a PFX certificate. Production explicitly requires a persistent key directory and PFX, or preferably managed external key protection. Check Render plan and persistent disk charges before creating a service.

Apply migrations separately using a reviewed migration script to the staging DB. Never enable schema migration on each application start. Check `GET /health/live` returns HTTP 200 and `GET /health/ready` returns 200 if DB accessible (503 if not).

## Shopier redirect

Your fixed backend callback **path** is:
`/api/integrations/shopier/oauth/callback`

Once the HTTPS web service is successfully deployed and the Render host is permanent, register the exact full URI:
`https://ACTUAL-RENDER-HOST.onrender.com/api/integrations/shopier/oauth/callback`

This is a template; replace the host with your verified real hostname. The bare callback without OAuth state returns HTTP 400 by design. The real Shopier gateway is intentionally disabled until the official app Client ID, Client Secret, endpoints, scope requirements, and verified seller identity response are confirmed. React can be deployed separately later.

## Production gates

- Full Shopier OAuth exchange, seller verification, refresh/revoke and review.
- Production-grade key management, database license, backups, rollback and incident monitoring.
- SQL Server concurrency tests on isolated disposable database, staging smoke tests and tenant security tests.
- Working frontend, bulk-upload pipeline, and operator reconciliation.
- **Never enable automatic remote publishing while the worker remains unvalidated.**

## Local container build

From `C:\Projects\ModaxaCommerce` run:

```powershell
docker build -f Dockerfile -t modaxa-api:local .
```

This only builds an image. It does not migrate a database or call Shopier.
