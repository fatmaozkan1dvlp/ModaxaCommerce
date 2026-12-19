using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

namespace Modaxa.API.Extensions
{
    public static class RateLimitingExtensions
    {
        public static IServiceCollection AddApiRateLimiting(
            this IServiceCollection services)
        {
            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode =
                    StatusCodes.Status429TooManyRequests;

                AddPolicy(options, "register", 5, 1);
                AddPolicy(options, "login", 10, 1);
                AddPolicy(options, "confirm-email", 10, 1);
                AddPolicy(options, "resend-confirmation", 3, 5);
                AddPolicy(options, "refresh", 30, 1);
                AddPolicy(options, "logout", 20, 1);
                AddPolicy(options, "shopier-oauth-begin", 10, 5);
                AddPolicy(options, "shopier-oauth-callback", 30, 5);

                options.OnRejected = async (context, cancellationToken) =>
                {
                    var response = context.HttpContext.Response;

                    if (context.Lease.TryGetMetadata(
                        MetadataName.RetryAfter,
                        out var retryAfter))
                    {
                        response.Headers["Retry-After"] =
                            Math.Ceiling(retryAfter.TotalSeconds)
                                .ToString(
                                    System.Globalization.CultureInfo
                                        .InvariantCulture);
                    }

                    var problemDetails = new ProblemDetails
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "Too many requests",
                        Detail = "Request limit exceeded. Please try again later.",
                        Instance = context.HttpContext.Request.Path
                    };

                    problemDetails.Extensions["traceId"] =
                        context.HttpContext.TraceIdentifier;

                    await response.WriteAsJsonAsync(
                        problemDetails,
                        options: null,
                        contentType: "application/problem+json",
                        cancellationToken: cancellationToken);
                };
            });

            return services;
        }

        private static void AddPolicy(
            RateLimiterOptions options,
            string policyName,
            int permitLimit,
            int windowMinutes)
        {
            options.AddPolicy(policyName, httpContext =>
            {
                var ipAddress = httpContext.Connection
                    .RemoteIpAddress;

                if (ipAddress?.IsIPv4MappedToIPv6 == true)
                {
                    ipAddress = ipAddress.MapToIPv4();
                }

                var partitionKey =
                    $"{policyName}:{ipAddress?.ToString() ?? "unknown"}";

                return RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey,
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = permitLimit,
                        Window = TimeSpan.FromMinutes(windowMinutes),
                        QueueLimit = 0,
                        QueueProcessingOrder =
                            QueueProcessingOrder.OldestFirst,
                        AutoReplenishment = true
                    });
            });
        }
    }
}
