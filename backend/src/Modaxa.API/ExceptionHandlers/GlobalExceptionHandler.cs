using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Modaxa.Domain.Exceptions;

namespace Modaxa.API.ExceptionHandlers
{
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;

        public GlobalExceptionHandler(
            ILogger<GlobalExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            var statusCode = exception switch
            {
                BusinessRuleException =>
                    StatusCodes.Status400BadRequest,

                HttpRequestException =>
                    StatusCodes.Status502BadGateway,

                _ => StatusCodes.Status500InternalServerError
            };

            if (statusCode >= 500)
            {
                _logger.LogError(
                    exception,
                    "An unexpected error occurred.");
            }
            else
            {
                _logger.LogWarning(
                    "Business rule violation: {Message}",
                    exception.Message);
            }

            var problemDetails = new ProblemDetails
            {
                Status = statusCode,

                Title = statusCode switch
                {
                    400 => "Business rule violation",
                    502 => "External API error",
                    _ => "Internal server error"
                },

                Detail = statusCode switch
                {
                    400 => exception.Message,
                    502 => "Shopier API request failed.",
                    _ => "An unexpected error occurred."
                },

                Instance = httpContext.Request.Path
            };

            problemDetails.Extensions["traceId"] =
                httpContext.TraceIdentifier;

            httpContext.Response.StatusCode = statusCode;

            await httpContext.Response.WriteAsJsonAsync(
                problemDetails,
                options: null,
                contentType: "application/problem+json",
                cancellationToken: cancellationToken);

            return true;
        }
    }
}
