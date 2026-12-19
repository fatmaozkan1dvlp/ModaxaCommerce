
using Modaxa.API.ExceptionHandlers;
using Modaxa.API.Extensions;
using Modaxa.Application;
using Modaxa.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Modaxa.Application.Interfaces.Authentication;
using Microsoft.IdentityModel.Tokens;
using Modaxa.Infrastructure.Identity;
using Modaxa.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;


var builder = WebApplication.CreateBuilder(args);

var jwtOptions = builder.Configuration
    .GetSection(JwtOptions.SectionName)
    .Get<JwtOptions>()
    ?? throw new InvalidOperationException(
        "JWT configuration is missing.");

if (string.IsNullOrWhiteSpace(jwtOptions.SecretKey))
{
    throw new InvalidOperationException(
        "JWT secret key is missing.");
}

if (string.IsNullOrWhiteSpace(jwtOptions.Issuer) ||
    string.IsNullOrWhiteSpace(jwtOptions.Audience))
{
    throw new InvalidOperationException(
        "JWT issuer or audience is missing.");
}

var jwtKeyBytes = Convert.FromBase64String(
    jwtOptions.SecretKey);

if (jwtKeyBytes.Length < 32)
{
    throw new InvalidOperationException(
        "JWT secret key must be at least 256 bits.");
}

builder.Services
    .AddAuthentication(
        JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        options.IncludeErrorDetails = false;

        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,

                ValidIssuer = jwtOptions.Issuer,

                ValidateAudience = true,

                ValidAudience = jwtOptions.Audience,

                ValidateLifetime = true,

                ValidateIssuerSigningKey = true,

                RequireExpirationTime = true,

                RequireSignedTokens = true,

                IssuerSigningKey =
                    new SymmetricSecurityKey(jwtKeyBytes),

                ValidAlgorithms = new[]
                {
                    SecurityAlgorithms.HmacSha256
                },

                ClockSkew = TimeSpan.Zero,

                NameClaimType = "sub"
            };


        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var userIdClaim = context.Principal?
                    .FindFirst("sub")?.Value;

                var sessionIdClaim = context.Principal?
                    .FindFirst("sid")?.Value;

                if (!Guid.TryParse(
                        userIdClaim,
                        out var userId) ||
                    !Guid.TryParse(
                        sessionIdClaim,
                        out var sessionId))
                {
                    context.Fail("Invalid session claims.");

                    return;
                }

                var sessionService = context.HttpContext
                    .RequestServices
                    .GetRequiredService<ISessionService>();

                var isActive = await sessionService
                    .IsSessionActiveAsync(
                        userId,
                        sessionId,
                        context.HttpContext.RequestAborted);

                if (!isActive)
                {
                    context.Fail("Session is no longer active.");
                }
            }
        };

    });

builder.Services.AddAuthorization();

builder.Services.AddApiRateLimiting();

// Controllers
builder.Services.AddControllers();

// OpenAPI
builder.Services.AddOpenApi();

// Exception handling
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// Application
builder.Services.AddApplication();

// Infrastructure
builder.Services.AddInfrastructure(
    builder.Configuration,
    builder.Environment);

var app = builder.Build();

// Global exception handler
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseRateLimiter();

app.UseAuthentication();

app.UseAuthorization();

// Liveness is intentionally independent of external services.
app.MapGet("/health/live", () =>
    Results.Ok(new { status = "alive" })).AllowAnonymous();

// Readiness is separate and checks real SQL connectivity.
app.MapGet("/health/ready", async (
    AppDbContext db, CancellationToken cancellationToken) =>
{
    try
    {
        return await db.Database.CanConnectAsync(cancellationToken)
            ? Results.Ok(new { status = "ready" })
            : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
    catch (Exception)
    {
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
}).AllowAnonymous();

app.MapControllers();

app.Run();
