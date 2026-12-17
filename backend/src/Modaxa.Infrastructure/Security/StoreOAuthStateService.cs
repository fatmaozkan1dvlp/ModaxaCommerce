using Microsoft.EntityFrameworkCore;
using Modaxa.Application.Interfaces.Authorization;
using Modaxa.Application.Interfaces.Security;
using Modaxa.Domain.Entities;
using Modaxa.Domain.Enums;
using Modaxa.Domain.Exceptions;
using Modaxa.Infrastructure.Persistence;

namespace Modaxa.Infrastructure.Security;

/// <summary>
/// One-time, durable authorization state. Consuming is a conditional
/// atomic SQL UPDATE: concurrent callbacks cannot both consume the same state.
/// </summary>
public sealed class StoreOAuthStateService(
    AppDbContext db,
    IWorkspaceAuthorizationService authorization)
    : IStoreOAuthStateService
{
    public async Task<OAuthStateTicket> BeginAsync(
        Guid workspaceId,
        Guid storeId,
        Guid userId,
        MarketplaceProvider provider,
        CancellationToken cancellationToken = default)
    {
        await authorization.EnsurePermissionAsync(
            workspaceId, userId,
            WorkspacePermission.ManageStores, cancellationToken);

        var isValid = await db.Stores.AnyAsync(x =>
            x.WorkspaceId == workspaceId &&
            x.Id == storeId &&
            x.IsActive &&
            x.Workspace.IsActive &&
            x.Provider == provider, cancellationToken);

        if (!isValid)
            throw new KeyNotFoundException("Active store not found.");

        var state = OAuthStateTokens.NewState();
        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddMinutes(10);

        db.StoreOAuthAttempts.Add(new StoreOAuthAttempt
        {
            WorkspaceId = workspaceId,
            StoreId = storeId,
            UserId = userId,
            Provider = provider,
            StateHash = OAuthStateTokens.Hash(state),
            ExpiresAt = expiresAt,
            CreatedAt = now.UtcDateTime
        });

        await db.SaveChangesAsync(cancellationToken);
        return new OAuthStateTicket(state, expiresAt);
    }

    public async Task<OAuthStateContext> ConsumeAsync(
        string state,
        MarketplaceProvider provider,
        CancellationToken cancellationToken = default)
    {
        var hash = OAuthStateTokens.Hash(state);
        var now = DateTimeOffset.UtcNow;

        // ExecuteUpdateAsync performs one atomic SQL operation, not a
        // read-then-write vulnerable to replay across multiple servers.
        var updated = await db.StoreOAuthAttempts
            .Where(x =>
                x.StateHash == hash &&
                x.Provider == provider &&
                x.ConsumedAt == null &&
                x.ExpiresAt > now)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(x => x.ConsumedAt, now),
                cancellationToken);

        if (updated != 1)
            throw new BusinessRuleException("OAuth state expired, invalid or already used.");

        var record = await db.StoreOAuthAttempts
            .AsNoTracking()
            .SingleAsync(x => x.StateHash == hash, cancellationToken);

        var storeStillActive = await db.Stores.AnyAsync(x =>
            x.WorkspaceId == record.WorkspaceId &&
            x.Id == record.StoreId &&
            x.Provider == provider &&
            x.IsActive &&
            x.Workspace.IsActive, cancellationToken);

        if (!storeStillActive)
            throw new UnauthorizedAccessException("Store is no longer active.");

        // The original initiating user's authorization is rechecked in
        // case workspace membership was revoked before the OAuth callback.
        await authorization.EnsurePermissionAsync(
            record.WorkspaceId,
            record.UserId,
            WorkspacePermission.ManageStores,
            cancellationToken);

        return new OAuthStateContext(
            record.WorkspaceId,
            record.StoreId,
            record.UserId,
            record.Provider);
    }
}
