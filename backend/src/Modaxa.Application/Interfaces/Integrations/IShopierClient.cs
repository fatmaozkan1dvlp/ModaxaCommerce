using Modaxa.Application.DTOs.Shopier;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace Modaxa.Application.Interfaces.Integrations
{
    public interface IShopierClient
    {
        Task<IReadOnlyList<ShopierProductDto>> GetProductsAsync(
        CancellationToken cancellationToken = default);

        Task<IReadOnlyList<ShopierCategoryDto>> GetCategoriesAsync(
            CancellationToken cancellationToken = default);

        Task<JsonElement> GetOrdersAsync(
            CancellationToken cancellationToken = default);

        Task<JsonElement> GetShopOwnerAsync(
            CancellationToken cancellationToken = default);

        Task<ShopierProductDto> CreateProductAsync(
            ShopierCreateProductDto product,
            CancellationToken cancellationToken = default);
    }
}
