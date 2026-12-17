using System.Net.Http.Headers;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Application.Interfaces.Integrations;
using Modaxa.Application.Interfaces.Repositories;
using Modaxa.Application.Interfaces.Security;
using Modaxa.Domain.Enums;
using Modaxa.Infrastructure.Integrations.Shopier;

namespace Modaxa.Infrastructure.Integrations.Marketplace;

/// <summary>
/// Creates a fresh logical Shopier API client for one specific store.
/// No token is shared via a singleton HttpClient default header.
/// </summary>
public interface IShopierStoreClientFactory
{
    Task<IShopierClient> CreateAsync(
        MarketplaceStoreContext context,
        CancellationToken cancellationToken = default);
}

public sealed class ShopierStoreClientFactory(
    IStoreRepository stores,
    IStoreCredentialRepository credentials,
    ICredentialEncryptionService encryption,
    IHttpClientFactory httpClientFactory,
    IHostEnvironment environment,
    IOptions<ShopierOptions> shopierOptions,
    LegacyShopierStoreGuard legacyGuard)
    : IShopierStoreClientFactory
{
    public async Task<IShopierClient> CreateAsync(
        MarketplaceStoreContext context,
        CancellationToken cancellationToken = default)
    {
        if (context.Provider != MarketplaceProvider.Shopier)
            throw new UnauthorizedAccessException("Incorrect provider.");

        var store = await stores.GetByIdAsync(
            context.WorkspaceId, context.StoreId, cancellationToken);

        if (store is null || !store.IsActive ||
            store.WorkspaceId != context.WorkspaceId ||
            store.Provider != MarketplaceProvider.Shopier ||
            store.Status != StoreStatus.Connected)
        {
            throw new UnauthorizedAccessException(
                "Store is inactive, missing or belongs to a different workspace.");
        }

        var credential = await credentials.GetByStoreIdAsync(
            context.WorkspaceId, context.StoreId, cancellationToken);

        string token;

        if (credential is not null)
        {
            ShopierStoreCredentialPolicy.EnsureValid(
                store, credential, DateTimeOffset.UtcNow);

            token = encryption.Decrypt(
                context.WorkspaceId,
                context.StoreId,
                "AccessToken",
                credential.EncryptedAccessToken);
        }
        else
        {
            // Legacy PAT is permitted only for the one explicitly allowed
            // development store; all other stores fail closed.
            if (!environment.IsDevelopment())
                throw new UnauthorizedAccessException(
                    "Store OAuth credentials are not configured.");

            await legacyGuard.EnsureAccessAsync(
                context, cancellationToken);

            token = shopierOptions.Value.AccessToken;
        }

        if (string.IsNullOrWhiteSpace(token) ||
            token.Contains('\r') ||
            token.Contains('\n'))
        {
            throw new UnauthorizedAccessException(
                "Shopier credentials are missing or invalid.");
        }

        var http = httpClientFactory.CreateClient("Shopier.StoreScoped");
        http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return new ShopierClient(http);
    }
}
