using Microsoft.Extensions.DependencyInjection;
using Modaxa.Application.Interfaces.Services;
using Modaxa.Application.Services;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(
            this IServiceCollection services)
        {
            services.AddScoped<IProductService,
                ProductService>();

            services.AddScoped<IShopierSyncService,
                ShopierSyncService>();

            services.AddScoped<ICategoryService,
                CategoryService>();

            services.AddScoped<IProductPublishService,
                ProductPublishService>();

            services.AddScoped<IMarketplaceReconciliationService,
                MarketplaceReconciliationService>();

            services.AddScoped<IStoreOAuthFlowService,
                StoreOAuthFlowService>();

            services.AddScoped<IProductImageService,
                ProductImageService>();

            services.AddScoped<IWorkspaceService, 
                WorkspaceService>();

            services.AddScoped<IStoreService, 
                StoreService>();

            return services;
        }
    }
}
