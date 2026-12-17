using Microsoft.EntityFrameworkCore;
using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Application.Interfaces.Security;
using Modaxa.Domain.Entities;
using Modaxa.Domain.Enums;
using Modaxa.Infrastructure.Persistence;

namespace Modaxa.Infrastructure.Security;

/// <summary>
/// Encrypts OAuth grants with the current tenant/store purpose and
/// atomically links the verified seller to its store. No public API
/// accepts these tokens from users.
/// </summary>
public sealed class StoreOAuthCredentialWriter(
    AppDbContext db,
    ICredentialEncryptionService encryption)
    : IStoreOAuthCredentialWriter
{
    public async Task StoreVerifiedGrantAsync(
        Guid workspaceId,
        Guid storeId,
        MarketplaceProvider provider,
        string verifiedExternalStoreId,
        OAuthCredentialGrant grant,
        CancellationToken cancellationToken = default)
    {
        var store = await db.Stores
            .SingleOrDefaultAsync(x =>
                x.WorkspaceId == workspaceId &&
                x.Id == storeId &&
                x.Workspace.IsActive,
                cancellationToken)
            ?? throw new KeyNotFoundException("Store was not found.");

        var now = DateTimeOffset.UtcNow;
        StoreOAuthCredentialPolicy.EnsureValid(
            store, workspaceId, storeId, provider,
            verifiedExternalStoreId, grant, now);

        var credential = await db.StoreCredentials
            .SingleOrDefaultAsync(x =>
                x.WorkspaceId == workspaceId &&
                x.StoreId == storeId,
                cancellationToken);

        var encryptedAccess = encryption.Encrypt(
            workspaceId, storeId, "AccessToken", grant.AccessToken);
        var encryptedRefresh = encryption.Encrypt(
            workspaceId, storeId, "RefreshToken", grant.RefreshToken);

        if (credential is null)
        {
            credential = new StoreCredential
            {
                WorkspaceId = workspaceId,
                StoreId = storeId
            };
            db.StoreCredentials.Add(credential);
        }

        credential.EncryptedAccessToken = encryptedAccess;
        credential.EncryptedRefreshToken = encryptedRefresh;
        credential.AccessTokenExpiresAt = grant.AccessTokenExpiresAt;
        credential.RefreshTokenExpiresAt = grant.RefreshTokenExpiresAt;
        credential.TokenType = "Bearer";
        credential.Scope = grant.Scope;
        credential.LastRefreshedAt = now;
        credential.UpdatedAt = now.UtcDateTime;

        store.ExternalStoreId = verifiedExternalStoreId.Trim();
        store.Status = StoreStatus.Connected;
        store.ConnectedAt ??= now;
        store.UpdatedAt = now.UtcDateTime;

        // One scoped DbContext SaveChanges commits both entities together;
        // rowversion on StoreCredential protects concurrent token rotation.
        await db.SaveChangesAsync(cancellationToken);
    }
}
