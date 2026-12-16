using Microsoft.EntityFrameworkCore;
using System.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Modaxa.Application.DTOs.Auth;
using Modaxa.Application.Interfaces.Authentication;
using Modaxa.Application.Interfaces.Email;
using Modaxa.Domain.Entities;
using Modaxa.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Encodings.Web;

namespace Modaxa.Infrastructure.Identity
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IEmailService _emailService;
        private readonly AuthOptions _authOptions;
        private readonly ILogger<AuthService> _logger;
        private readonly ITokenService _tokenService;
        private readonly AppDbContext _context;
        private readonly ISessionLockService _sessionLockService;
        private readonly JwtOptions _jwtOptions;

        public AuthService(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IEmailService emailService,
            IOptions<AuthOptions> authOptions,
            ILogger<AuthService> logger,
            ITokenService tokenService,
            AppDbContext context,
            ISessionLockService sessionLockService,
            IOptions<JwtOptions> jwtOptions)
            
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _emailService = emailService;
            _authOptions = authOptions.Value;
            _logger = logger;
            _tokenService = tokenService;
            _context = context;
            _sessionLockService = sessionLockService;
            _jwtOptions = jwtOptions.Value;
        }

        public async Task<RegisterResultDto> RegisterAsync(
            RegisterRequestDto request,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var email = request.Email.Trim();
            var firstName = request.FirstName.Trim();
            var lastName = request.LastName.Trim();

            if (firstName.Length < 2 || lastName.Length < 2)
            {
                return new RegisterResultDto
                {
                    Success = false,
                    Errors = new List<string>
                {
                    "First name and last name must contain at least two characters."
                }
                };
            }

            if (request.Password != request.ConfirmPassword)
            {
                return new RegisterResultDto
                {
                    Success = false,
                    Errors = new List<string>
                {
                    "Passwords do not match."
                }
                };
            }

            var user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                FirstName = firstName,
                LastName = lastName,
                Email = email,
                UserName = email,
                EmailConfirmed = false,
                CreatedAt = DateTime.UtcNow
            };

            var result = await _userManager.CreateAsync(
                user,
                request.Password);

            if (!result.Succeeded)
            {
                return new RegisterResultDto
                {
                    Success = false,
                    Errors = result.Errors
                        .Select(error => error.Description)
                        .ToList()
                };
            }

            await TrySendConfirmationEmailAsync(
                user,
                cancellationToken);

            return new RegisterResultDto
            {
                Success = true,
                User = MapToDto(user)
            };
        }


        public async Task<LoginResultDto> LoginAsync(
            LoginRequestDto request,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var email = request.Email.Trim();

            var user = await _userManager.FindByEmailAsync(email);

            if (user is null)
            {
                return InvalidLoginResult();
            }

            var signInResult = await _signInManager
                .CheckPasswordSignInAsync(
                    user,
                    request.Password,
                    lockoutOnFailure: true);

            if (!signInResult.Succeeded)
            {
                return InvalidLoginResult();
            }

            var userDto = MapToDto(user);

            var sessionId = Guid.NewGuid();

            var sessionCreatedAt = DateTime.UtcNow;

            var tokens = _tokenService.GenerateTokens(
                userDto,
                sessionId,
                sessionCreatedAt);

            var refreshToken = new RefreshToken
            {
                UserId = user.Id,

                SessionId = sessionId,

                TokenHash = _tokenService.HashRefreshToken(
                    tokens.RefreshToken),

                ExpiresAt = tokens.RefreshTokenExpiresAt,

                CreatedAt = sessionCreatedAt
            };

            await _context.RefreshTokens.AddAsync(
                refreshToken,
                cancellationToken);

            await _context.SaveChangesAsync(
                cancellationToken);

            return new LoginResultDto
            {
                Success = true,
                User = userDto,
                Tokens = tokens,
                Message = "Login successful."
            };
        }


        public async Task<LoginResultDto> RefreshAsync(
            RefreshTokenRequestDto request,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var tokenHash = _tokenService.HashRefreshToken(
                request.RefreshToken);

            var tokenReference = await _context.RefreshTokens
                .AsNoTracking()
                .Where(x => x.TokenHash == tokenHash)
                .Select(x => new
                {
                    x.SessionId
                })
                .SingleOrDefaultAsync(cancellationToken);

            if (tokenReference is null)
            {
                return InvalidRefreshResult();
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.ReadCommitted,
                    cancellationToken);

            await _sessionLockService.AcquireAsync(
                tokenReference.SessionId,
                cancellationToken);

            var existingToken = await _context.RefreshTokens
                .SingleOrDefaultAsync(
                    x => x.TokenHash == tokenHash,
                    cancellationToken);

            if (existingToken is null)
            {
                return InvalidRefreshResult();
            }

            if (existingToken.IsRevoked)
            {
                if (existingToken.ReplacedByTokenId.HasValue)
                {
                    await RevokeSessionAsync(
                        existingToken.UserId,
                        existingToken.SessionId,
                        "Refresh token reuse detected.",
                        cancellationToken);

                    await transaction.CommitAsync(
                        cancellationToken);

                    _logger.LogWarning(
                        "Refresh token reuse detected for session {SessionId}.",
                        existingToken.SessionId);
                }

                return InvalidRefreshResult();
            }

            if (existingToken.IsExpired)
            {
                return InvalidRefreshResult();
            }

            var user = await _userManager.FindByIdAsync(
                existingToken.UserId.ToString());

            if (user is null ||
                !user.EmailConfirmed ||
                await _userManager.IsLockedOutAsync(user))
            {
                return InvalidRefreshResult();
            }


            var sessionCreatedAt = await _context.RefreshTokens
                .Where(x =>
                    x.UserId == existingToken.UserId &&
                    x.SessionId == existingToken.SessionId)
                .MinAsync(
                    x => x.CreatedAt,
                    cancellationToken);

            var sessionExpiresAt = sessionCreatedAt
                .AddDays(_jwtOptions.MaxSessionLifetimeDays);

            if (DateTime.UtcNow >= sessionExpiresAt)
            {
                await RevokeSessionAsync(
                    existingToken.UserId,
                    existingToken.SessionId,
                    "Maximum session lifetime exceeded.",
                    cancellationToken);

                await transaction.CommitAsync(
                    cancellationToken);

                return InvalidRefreshResult();
            }

            var userDto = MapToDto(user);

            var tokens = _tokenService.GenerateTokens(
                userDto,
                existingToken.SessionId,
                sessionCreatedAt);


            var now = DateTime.UtcNow;

            var newRefreshToken = new RefreshToken
            {
                UserId = user.Id,

                SessionId = existingToken.SessionId,

                TokenHash = _tokenService.HashRefreshToken(
                    tokens.RefreshToken),

                CreatedAt = now,

                ExpiresAt = tokens.RefreshTokenExpiresAt
            };

            existingToken.RevokedAt = now;

            existingToken.RevocationReason =
                "Replaced by a new refresh token.";

            existingToken.ReplacedByTokenId =
                newRefreshToken.Id;

            existingToken.UpdatedAt = now;

            await _context.RefreshTokens.AddAsync(
                newRefreshToken,
                cancellationToken);

            await _context.SaveChangesAsync(
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);

            return new LoginResultDto
            {
                Success = true,

                User = userDto,

                Tokens = tokens,

                Message = "Token refreshed successfully."
            };
        }

        public async Task<AuthOperationResultDto> ConfirmEmailAsync(
            ConfirmEmailRequestDto request,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var user = await _userManager.FindByIdAsync(
                request.UserId.ToString());

            if (user is null)
            {
                return InvalidConfirmationResult();
            }

            string decodedToken;

            try
            {
                decodedToken = Encoding.UTF8.GetString(
                    WebEncoders.Base64UrlDecode(request.Token));
            }
            catch (FormatException)
            {
                return InvalidConfirmationResult();
            }

            var result = await _userManager.ConfirmEmailAsync(
                user,
                decodedToken);

            if (!result.Succeeded)
            {
                return InvalidConfirmationResult();
            }

            return new AuthOperationResultDto
            {
                Success = true,
                Message = "Email confirmed successfully."
            };
        }

        public async Task<AuthOperationResultDto> ResendConfirmationAsync(
            ResendConfirmationRequestDto request,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var user = await _userManager.FindByEmailAsync(
                request.Email.Trim());

            if (user is not null && !user.EmailConfirmed)
            {
                await TrySendConfirmationEmailAsync(
                    user,
                    cancellationToken);
            }

            return new AuthOperationResultDto
            {
                Success = true,
                Message = "If the account exists and requires confirmation, a confirmation email will be sent."
            };
        }

        private async Task TrySendConfirmationEmailAsync(
            ApplicationUser user,
            CancellationToken cancellationToken)
        {
            try
            {
                await SendConfirmationEmailAsync(
                    user,
                    cancellationToken);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception)
            {
                _logger.LogWarning(
                    "Confirmation email delivery failed for user {UserId}.",
                    user.Id);
            }
        }

        private async Task SendConfirmationEmailAsync(
            ApplicationUser user,
            CancellationToken cancellationToken)
        {
            var token = await _userManager
                .GenerateEmailConfirmationTokenAsync(user);

            var encodedToken = WebEncoders.Base64UrlEncode(
                Encoding.UTF8.GetBytes(token));

            var baseUrl = _authOptions.FrontendBaseUrl.TrimEnd('/');

            var confirmationUrl = QueryHelpers.AddQueryString(
                $"{baseUrl}/confirm-email",
                new Dictionary<string, string?>
                {
                    ["userId"] = user.Id.ToString(),
                    ["token"] = encodedToken
                });

            var safeName = HtmlEncoder.Default.Encode(
                user.FirstName);

            var safeUrl = HtmlEncoder.Default.Encode(
                confirmationUrl);

            var htmlBody = $"""
            <h2>Welcome to Modaxa Commerce</h2>

            <p>Hello {safeName},</p>

            <p>Please confirm your email address
            to activate your account.</p>

            <p>
                <a href="{safeUrl}">
                    Confirm Email Address
                </a>
            </p>

            <p>If you did not create this account,
            you can ignore this email.</p>

            <p>Modaxa Commerce Team</p>
            """;

            await _emailService.SendAsync(
                user.Email!,
                "Confirm your email address",
                htmlBody,
                cancellationToken);
        }


        public async Task<UserDto?> GetCurrentUserAsync(
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var user = await _userManager.FindByIdAsync(
                userId.ToString());

            if (user is null ||
                !user.EmailConfirmed ||
                await _userManager.IsLockedOutAsync(user))
            {
                return null;
            }

            return MapToDto(user);
        }


        public async Task LogoutAsync(
            LogoutRequestDto request,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var tokenHash = _tokenService.HashRefreshToken(
                request.RefreshToken);

            var tokenReference = await _context.RefreshTokens
                .AsNoTracking()
                .Where(x => x.TokenHash == tokenHash)
                .Select(x => new
                {
                    x.SessionId
                })
                .SingleOrDefaultAsync(cancellationToken);

            if (tokenReference is null)
            {
                return;
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.ReadCommitted,
                    cancellationToken);

            await _sessionLockService.AcquireAsync(
                tokenReference.SessionId,
                cancellationToken);

            var existingToken = await _context.RefreshTokens
                .SingleOrDefaultAsync(
                    x => x.TokenHash == tokenHash,
                    cancellationToken);

            if (existingToken is null)
            {
                return;
            }

            await RevokeSessionAsync(
                existingToken.UserId,
                existingToken.SessionId,
                "User logged out.",
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);
        }

        private static AuthOperationResultDto InvalidConfirmationResult()
        {
            return new AuthOperationResultDto
            {
                Success = false,
                Message = "Invalid or expired confirmation token."
            };
        }

        private static UserDto MapToDto(ApplicationUser user)
        {
            return new UserDto
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email ?? string.Empty,
                EmailConfirmed = user.EmailConfirmed,
                CreatedAt = user.CreatedAt
            };
        }


        private static LoginResultDto InvalidLoginResult()
        {
            return new LoginResultDto
            {
                Success = false,
                Message = "Invalid credentials or account is not available for sign-in."
            };
        }


        private static LoginResultDto InvalidRefreshResult()
        {
            return new LoginResultDto
            {
                Success = false,

                Message = "Invalid or expired refresh token."
            };
        }



        private async Task RevokeSessionAsync(
            Guid userId,
            Guid sessionId,
            string reason,
            CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;

            var activeTokens = await _context.RefreshTokens
                .Where(x =>
                    x.UserId == userId &&
                    x.SessionId == sessionId &&
                    x.RevokedAt == null &&
                    x.ExpiresAt > now)
                .ToListAsync(cancellationToken);

            foreach (var token in activeTokens)
            {
                token.RevokedAt = now;

                token.RevocationReason = reason;

                token.UpdatedAt = now;
            }

            await _context.SaveChangesAsync(
                cancellationToken);
        }


    }

}
