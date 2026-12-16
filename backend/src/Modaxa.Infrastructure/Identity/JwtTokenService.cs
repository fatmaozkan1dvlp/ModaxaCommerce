using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Modaxa.Application.DTOs.Auth;
using Modaxa.Application.Interfaces.Authentication;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Modaxa.Infrastructure.Identity
{
    public class JwtTokenService : ITokenService
    {
        private readonly JwtOptions _options;
        private readonly SymmetricSecurityKey _signingKey;

        public JwtTokenService(IOptions<JwtOptions> options)
        {
            _options = options.Value;

            if (string.IsNullOrWhiteSpace(_options.SecretKey))
            {
                throw new InvalidOperationException(
                    "JWT secret key is missing.");
            }

            var keyBytes = Convert.FromBase64String(
                _options.SecretKey);

            if (keyBytes.Length < 32)
            {
                throw new InvalidOperationException(
                    "JWT secret key must be at least 256 bits.");
            }

            _signingKey = new SymmetricSecurityKey(keyBytes);
        }


        public TokenResultDto GenerateTokens(
            UserDto user,
            Guid sessionId,
            DateTime sessionCreatedAt)
        {
            var now = DateTime.UtcNow;

            var sessionExpiresAt = sessionCreatedAt
                .AddDays(_options.MaxSessionLifetimeDays);

            if (sessionExpiresAt <= now)
            {
                throw new InvalidOperationException(
                    "Session lifetime has expired.");
            }

            var accessTokenExpiresAt = now.AddMinutes(
                _options.AccessTokenExpirationMinutes);

            var refreshTokenExpiresAt = now.AddDays(
                _options.RefreshTokenExpirationDays);

            if (accessTokenExpiresAt > sessionExpiresAt)
            {
                accessTokenExpiresAt = sessionExpiresAt;
            }

            if (refreshTokenExpiresAt > sessionExpiresAt)
            {
                refreshTokenExpiresAt = sessionExpiresAt;
            }

            var claims = new List<Claim>
    {
        new(
            JwtRegisteredClaimNames.Sub,
            user.Id.ToString()),

        new(
            JwtRegisteredClaimNames.Jti,
            Guid.NewGuid().ToString()),

        new(
            JwtRegisteredClaimNames.Iat,
            new DateTimeOffset(now)
                .ToUnixTimeSeconds().ToString(),
            ClaimValueTypes.Integer64),

        new(
            "sid",
            sessionId.ToString())
    };

            var credentials = new SigningCredentials(
                _signingKey,
                SecurityAlgorithms.HmacSha256);

            var jwtToken = new JwtSecurityToken(
                issuer: _options.Issuer,
                audience: _options.Audience,
                claims: claims,
                notBefore: now,
                expires: accessTokenExpiresAt,
                signingCredentials: credentials);

            var accessToken =
                new JwtSecurityTokenHandler()
                    .WriteToken(jwtToken);

            var refreshToken = Convert.ToBase64String(
                RandomNumberGenerator.GetBytes(64));

            return new TokenResultDto
            {
                AccessToken = accessToken,
                AccessTokenExpiresAt = accessTokenExpiresAt,
                RefreshToken = refreshToken,
                RefreshTokenExpiresAt = refreshTokenExpiresAt
            };
        }

        public string HashRefreshToken(string refreshToken)
        {
            var tokenBytes = Encoding.UTF8.GetBytes(
                refreshToken);

            var hashBytes = SHA256.HashData(tokenBytes);

            return Convert.ToHexString(hashBytes);
        }
    }
}
