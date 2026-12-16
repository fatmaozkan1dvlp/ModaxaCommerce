using Modaxa.Application.DTOs.Auth;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Authentication
{
    public interface ITokenService
    {
        TokenResultDto GenerateTokens(
        UserDto user,
        Guid sessionId,
        DateTime sessionCreatedAt);

        string HashRefreshToken(string refreshToken);
    }
}
