using Modaxa.Application.DTOs.Auth;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Authentication
{
    public interface IAuthService
    {
        Task<RegisterResultDto> RegisterAsync(
        RegisterRequestDto request,
        CancellationToken cancellationToken = default);

        Task<AuthOperationResultDto> ConfirmEmailAsync(
            ConfirmEmailRequestDto request,
            CancellationToken cancellationToken = default);

        Task<AuthOperationResultDto> ResendConfirmationAsync(
            ResendConfirmationRequestDto request,
            CancellationToken cancellationToken = default);

        Task<LoginResultDto> LoginAsync(
            LoginRequestDto request,
            CancellationToken cancellationToken = default);

        Task<LoginResultDto> RefreshAsync(
            RefreshTokenRequestDto request,
            CancellationToken cancellationToken = default);

        Task<UserDto?> GetCurrentUserAsync(
            Guid userId,
            CancellationToken cancellationToken = default);

        Task LogoutAsync(
            LogoutRequestDto request,
            CancellationToken cancellationToken = default);
    }
}
