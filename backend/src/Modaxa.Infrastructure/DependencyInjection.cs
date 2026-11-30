
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Modaxa.Application.Interface.Repositories;
using Modaxa.Application.Interfaces.Integrations;
using Modaxa.Infrastructure.Integrations.Shopier;
using Modaxa.Infrastructure.Persistence;
using Modaxa.Infrastructure.Repositories;
using System.Net.Http.Headers;

namespace Modaxa.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Database
        var connectionString =
            configuration.GetConnectionString(
                "DefaultConnection")
            ?? throw new InvalidOperationException(
                "Database connection string not found.");

        services.AddDbContext<AppDbContext>(options =>
        {
            options.UseSqlServer(connectionString);
        });

        // Repositories
        services.AddScoped<IProductRepository,
            ProductRepository>();

        services.AddScoped<ICategoryRepository,
            CategoryRepository>();

        // Shopier Options
        services.Configure<ShopierOptions>(
            configuration.GetSection(
                ShopierOptions.SectionName));

        // Shopier HttpClient
        services.AddHttpClient<IShopierClient, ShopierClient>(
            (serviceProvider, client) =>
            {
                var options = serviceProvider
                    .GetRequiredService<IOptions<ShopierOptions>>()
                    .Value;

                if (string.IsNullOrWhiteSpace(
                    options.AccessToken))
                {
                    throw new InvalidOperationException(
                        "Shopier access token not found.");
                }

                client.BaseAddress = new Uri(options.BaseUrl);

                client.Timeout = TimeSpan.FromSeconds(
                    options.TimeoutSeconds);

                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue(
                        "Bearer",
                        options.AccessToken);

                client.DefaultRequestHeaders.Accept.Add(
                    new MediaTypeWithQualityHeaderValue(
                        "application/json"));
            });

        return services;
    }
}
