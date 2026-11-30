using Modaxa.Application.DTOs.Products;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Services
{
    public interface IProductPublishService
    {
        Task<ProductPublishResultDto?> PublishAsync(
            Guid productId,
            CancellationToken cancellationToken = default);
    }
}
