using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Modaxa.Application.Interfaces.Authentication;
using Modaxa.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Infrastructure.Identity
{
    public class SessionService : ISessionService
    {
        private readonly AppDbContext _context;

        private readonly UserManager<ApplicationUser>
            _userManager;

        private readonly JwtOptions _jwtOptions;

        public SessionService(
            AppDbContext context,
            UserManager<ApplicationUser> userManager,
            IOptions<JwtOptions> jwtOptions)
        {
            _context = context;
            _userManager = userManager;
            _jwtOptions = jwtOptions.Value;
        }

        public async Task<bool> IsSessionActiveAsync(
            Guid userId,
            Guid sessionId,
            CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;

            var session = await _context.RefreshTokens
                .AsNoTracking()
                .Where(x =>
                    x.UserId == userId &&
                    x.SessionId == sessionId)
                .GroupBy(x => x.SessionId)
                .Select(group => new
                {
                    CreatedAt = group.Min(x => x.CreatedAt),

                    HasActiveToken = group.Any(x =>
                        x.RevokedAt == null &&
                        x.ExpiresAt > now)
                })
                .SingleOrDefaultAsync(cancellationToken);

            if (session is null ||
                !session.HasActiveToken)
            {
                return false;
            }

            if (now >= session.CreatedAt.AddDays(
                _jwtOptions.MaxSessionLifetimeDays))
            {
                return false;
            }

            var user = await _userManager.FindByIdAsync(
                userId.ToString());

            if (user is null ||
                !user.EmailConfirmed ||
                await _userManager.IsLockedOutAsync(user))
            {
                return false;
            }

            return true;
        }
    }
}
