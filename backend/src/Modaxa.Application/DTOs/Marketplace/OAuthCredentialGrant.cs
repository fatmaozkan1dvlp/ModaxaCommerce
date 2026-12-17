namespace Modaxa.Application.DTOs.Marketplace;

/// <summary>
/// Internal-only server-to-server OAuth grant. Never return this DTO
/// to the frontend or log its fields.
/// </summary>
public sealed record OAuthCredentialGrant(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset AccessTokenExpiresAt,
    DateTimeOffset? RefreshTokenExpiresAt,
    string? Scope,
    string TokenType = "Bearer");
