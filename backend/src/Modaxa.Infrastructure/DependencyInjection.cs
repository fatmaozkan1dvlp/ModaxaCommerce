using Microsoft.AspNetCore.DataProtection;
using Modaxa.Application.Interfaces.Security;
using Modaxa.Infrastructure.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Modaxa.Application.Interfaces.Repositories;
using Modaxa.Application.Interfaces.Authentication;
using Modaxa.Application.Interfaces.Email;
using Modaxa.Application.Interfaces.Integrations;
using Modaxa.Application.Interfaces.Services;
using Modaxa.Application.Interfaces.Authorization;
using Modaxa.Application.Interfaces.Integrations.Marketplace;
using Modaxa.Infrastructure.Integrations.Marketplace;
using Modaxa.Infrastructure.Authorization;
using Modaxa.Infrastructure.Services;
using Modaxa.Infrastructure.Identity;
using Modaxa.Infrastructure.Integrations.Shopier;
using Modaxa.Infrastructure.Persistence;
using Modaxa.Infrastructure.Persistence.Repositories;
using Modaxa.Infrastructure.Services.Email;
using System.Net.Http.Headers;

namespace Modaxa.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        Microsoft.Extensions.Hosting.IHostEnvironment environment)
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

        // Staging and production must persist keys across deployments.
        // Production on Linux fails closed without PFX encryption at rest.
        var dataProtection = services.AddDataProtection()
            .SetApplicationName("ModaxaCommerce");

        var configuredKeys = configuration["Security:DataProtectionKeyDirectory"];
        if (!string.IsNullOrWhiteSpace(configuredKeys))
        {
            var directory = new DirectoryInfo(Path.GetFullPath(configuredKeys));
            directory.Create();
            dataProtection.PersistKeysToFileSystem(directory);

            var certificatePath =
                configuration["Security:DataProtectionCertificatePath"];
            if (!string.IsNullOrWhiteSpace(certificatePath))
            {
                var password =
                    configuration["Security:DataProtectionCertificatePassword"];
                if (string.IsNullOrWhiteSpace(password))
                    throw new InvalidOperationException(
                        "Data Protection certificate password is missing.");

                var certificate =
                    System.Security.Cryptography.X509Certificates
                        .X509CertificateLoader.LoadPkcs12FromFile(
                            certificatePath, password);
                dataProtection.ProtectKeysWithCertificate(certificate);
            }
            else if (OperatingSystem.IsWindows())
            {
                dataProtection.ProtectKeysWithDpapi();
            }
            else if (environment.IsProduction())
            {
                throw new InvalidOperationException(
                    "Production requires Data Protection key encryption at rest.");
            }
        }
        else if (OperatingSystem.IsWindows())
        {
            // Preserve original local Windows DPAPI behavior.
            var keys = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "ModaxaCommerce", "DataProtectionKeys");
            Directory.CreateDirectory(keys);
            dataProtection.PersistKeysToFileSystem(
                new DirectoryInfo(keys)).ProtectKeysWithDpapi();
        }
        else if (environment.IsProduction())
        {
            throw new InvalidOperationException(
                "Production requires persistent Data Protection key storage.");
        }

        // ASP.NET Core Identity
        services.AddIdentityCore<ApplicationUser>(options =>
        {
            // Password settings
            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;
            options.Password.RequiredUniqueChars = 4;

            // User settings
            options.User.RequireUniqueEmail = true;

            // Account lockout settings
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan =
                TimeSpan.FromMinutes(15);

            // Sign-in settings
            options.SignIn.RequireConfirmedEmail = true;
        })
        .AddRoles<IdentityRole<Guid>>()
        .AddEntityFrameworkStores<AppDbContext>()
        .AddSignInManager()
        .AddDefaultTokenProviders();

        // Repositories
        services.AddScoped<IProductRepository, ProductRepository>();

        services.AddScoped<ICategoryRepository, CategoryRepository>();

        services.AddScoped<IWorkspaceRepository, WorkspaceRepository>();

        services.AddScoped<IStoreRepository, StoreRepository>();

        services.AddScoped<IStoreCredentialRepository, StoreCredentialRepository>();

        services.AddScoped<IStoreOAuthCredentialWriter, StoreOAuthCredentialWriter>();

        services.AddScoped<IStoreOAuthStateService, StoreOAuthStateService>();

        services.AddScoped<IStoreDisconnectService, StoreDisconnectService>();

        services.AddScoped<IMarketplaceOAuthGateway, ShopierOAuthGateway>();

        services.AddScoped<IProductListingRepository, ProductListingRepository>();

        services.AddScoped<IPublishJobService, PublishJobService>();

        // Internal claim/finalize service only; no background dispatcher enabled.
        services.AddScoped<IPublishJobLifecycleService, PublishJobLifecycleService>();


        services.AddScoped<ICredentialEncryptionService, CredentialEncryptionService>();

        services.AddScoped<IAuthService, AuthService>();

        services.AddScoped<ITokenService, JwtTokenService>();

        services.AddScoped<ISessionService, SessionService>();

        services.AddScoped<IEmailService, EmailService>();

        services.AddScoped<ISessionLockService, SessionLockService>();

        services.AddScoped<IWorkspaceMemberService, WorkspaceMemberService>();

        services.AddScoped<IWorkspaceAuthorizationService, WorkspaceAuthorizationService>();

        services.AddScoped<ILegacyShopierAccessService, LegacyShopierAccessService>();

        services.AddScoped<LegacyShopierStoreGuard>();

        services.AddScoped<IShopierStoreClientFactory, ShopierStoreClientFactory>();

        services.AddHttpClient("Shopier.StoreScoped", (serviceProvider, client) =>
        {
            var options = serviceProvider
                .GetRequiredService<IOptions<ShopierOptions>>().Value;

            var baseUrl = new Uri(options.BaseUrl, UriKind.Absolute);
            if (baseUrl.Scheme != Uri.UriSchemeHttps)
                throw new InvalidOperationException(
                    "Shopier API base URL must use HTTPS.");

            client.BaseAddress = baseUrl;
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
            client.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));
        })
        .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
        {
            AllowAutoRedirect = false
        });

        services.AddScoped<ILegacyShopierStoreContextResolver, LegacyShopierStoreContextResolver>();

        services.AddScoped<
            IMarketplaceProvider,
            ShopierMarketplaceProvider>();

        services.AddScoped<
            IMarketplaceProviderFactory,
            MarketplaceProviderFactory>();


        services.Configure<AuthOptions>(
    configuration.GetSection(AuthOptions.SectionName));

        services.Configure<EmailOptions>(
    configuration.GetSection(EmailOptions.SectionName));


        services.Configure<JwtOptions>(
    configuration.GetSection(JwtOptions.SectionName));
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

                // Never require a legacy PAT just to resolve provider metadata.
                // ShopierClient rejects actual requests when no PAT is configured.
                client.BaseAddress = new Uri(options.BaseUrl);

                client.Timeout = TimeSpan.FromSeconds(
                    options.TimeoutSeconds);

                if (!string.IsNullOrWhiteSpace(options.AccessToken))
                {
                    client.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue(
                            "Bearer",
                            options.AccessToken);
                }

                client.DefaultRequestHeaders.Accept.Add(
                    new MediaTypeWithQualityHeaderValue(
                        "application/json"));
            });

        return services;
    }
}
