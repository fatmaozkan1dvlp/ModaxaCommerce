using Modaxa.Application.DTOs.Shopier;
using Modaxa.Application.Interfaces.Integrations;
using System;
using System.Collections.Generic;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace Modaxa.Infrastructure.Integrations.Shopier
{
    public class ShopierClient : IShopierClient
    {
        private readonly HttpClient _httpClient;

        public ShopierClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }


        public async Task<IReadOnlyList<ShopierProductDto>>
            GetProductsAsync(
                CancellationToken cancellationToken = default)
        {
            const int pageSize = 10;
            const int maxPages = 1000;

            var allProducts = new List<ShopierProductDto>();

            var receivedIds = new HashSet<string>(
                StringComparer.Ordinal);

            for (int page = 1; page <= maxPages; page++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var endpoint =
                    $"products?limit={pageSize}&page={page}";

                var products =
                    await GetAsync<List<ShopierProductDto>>(
                        endpoint,
                        cancellationToken);

                if (products.Count == 0)
                {
                    return allProducts;
                }

                foreach (var product in products)
                {
                    if (string.IsNullOrWhiteSpace(product.Id))
                    {
                        throw new HttpRequestException(
                            "Shopier returned a product without an ID.");
                    }

                    if (!receivedIds.Add(product.Id))
                    {
                        throw new HttpRequestException(
                            "Duplicate product detected during pagination.");
                    }

                    allProducts.Add(product);
                }
            }

            throw new HttpRequestException(
                "Shopier pagination safety limit exceeded.");
        }


        public async Task<IReadOnlyList<ShopierCategoryDto>>
            GetCategoriesAsync(
                CancellationToken cancellationToken = default)
        {
            return await GetAsync<List<ShopierCategoryDto>>(
                "categories",
                cancellationToken);
        }

        public Task<JsonElement> GetOrdersAsync(
            CancellationToken cancellationToken = default)
        {
            return GetAsync<JsonElement>(
                "orders",
                cancellationToken);
        }

        public Task<JsonElement> GetShopOwnerAsync(
            CancellationToken cancellationToken = default)
        {
            return GetAsync<JsonElement>(
                "shop/owner",
                cancellationToken);
        }


        public async Task<ShopierProductDto> CreateProductAsync(
            ShopierCreateProductDto product,
            CancellationToken cancellationToken = default)
        {
            EnsureConfigured();

            using var response = await _httpClient.PostAsJsonAsync(
                "products",
                product,
                cancellationToken);

            response.EnsureSuccessStatusCode();

            var result = await response.Content
                .ReadFromJsonAsync<ShopierProductDto>(
                    cancellationToken: cancellationToken);

            if (result is null ||
                string.IsNullOrWhiteSpace(result.Id))
            {
                throw new JsonException(
                    "Shopier product ID was not returned.");
            }

            return result;
        }


        private void EnsureConfigured()
        {
            var auth = _httpClient.DefaultRequestHeaders.Authorization;

            if (auth is null ||
                !string.Equals(auth.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase) ||
                string.IsNullOrWhiteSpace(auth.Parameter))
            {
                throw new InvalidOperationException(
                    "Legacy Shopier PAT is not configured. " +
                    "This client cannot make an API request without credentials.");
            }
        }

        private async Task<T> GetAsync<T>(
            string endpoint,
            CancellationToken cancellationToken)
        {
            EnsureConfigured();

            using var response = await _httpClient.GetAsync(
                endpoint,
                cancellationToken);

            response.EnsureSuccessStatusCode();

            var result = await response.Content
                .ReadFromJsonAsync<T>(
                    cancellationToken: cancellationToken);

            if (result is null)
            {
                throw new JsonException(
                    "Shopier returned an empty response.");
            }

            return result;
        }
    }
}
