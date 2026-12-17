
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Modaxa.Domain.Exceptions;
using Modaxa.Application.Exceptions;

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
            var (statusCode, title, detail) = exception switch
            {
                SessionLockException => (
                    StatusCodes.Status503ServiceUnavailable,
                    "Session temporarily unavailable",
                    "Another session operation is in progress."
                ),

                SqlException { Number: 1205 } => (
                    StatusCodes.Status503ServiceUnavailable,
                    "Database temporarily unavailable",
                    "A concurrent database operation failed."
                ),

                DbUpdateException
                {
                    InnerException: SqlException { Number: 1205 }
                } => (
                    StatusCodes.Status503ServiceUnavailable,
                    "Database temporarily unavailable",
                    "A concurrent database operation failed."
                ),

                DbUpdateException
                {
                    InnerException: SqlException sqlException
                } when sqlException.Number is 2601 or 2627 => (
                    StatusCodes.Status409Conflict,
                    "Duplicate resource",
                    "The resource already exists or is being processed."
                ),

                DbUpdateConcurrencyException => (
                    StatusCodes.Status409Conflict,
                    "Concurrency conflict",
                    "The resource was modified by another operation."
                ),

                BusinessRuleException => (
                    StatusCodes.Status400BadRequest,
                    "Business rule violation",
                    exception.Message
                ),

                HttpRequestException => (
                    StatusCodes.Status502BadGateway,
                    "External API error",
                    "Shopier API request failed."
                ),

                KeyNotFoundException => (
                    404,
                    "Resource not found",
                    "The requested resource could not be found."),

                UnauthorizedAccessException => (
                    403,
                    "Forbidden",
                    "Insufficient permissions."),

                _ => (
                    StatusCodes.Status500InternalServerError,
                    "Internal server error",
                    "An unexpected error occurred."
                )
            };

            if (statusCode ==
                StatusCodes.Status500InternalServerError)
            {
                _logger.LogError(
                    exception,
                    "An unexpected error occurred.");
            }
            else if (statusCode >= 500)
            {
                _logger.LogWarning(
                    exception,
                    "Service operation failed. Status: {StatusCode}",
                    statusCode);
            }
            else
            {
                _logger.LogWarning(
                    "Request failed. Status: {StatusCode}, Title: {Title}",
                    statusCode,
                    title);
            }

            var problemDetails = new ProblemDetails
            {
                Status = statusCode,

                Title = title,

                Detail = detail,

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
