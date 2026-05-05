using CentralizedAccessManagement.Application.Contracts.Auth;

namespace CentralizedAccessManagement.Application.Interfaces;

public interface ITokenService
{
    Task<TokenResponse> LoginAsync(TokenRequest request, CancellationToken cancellationToken = default);

    Task<TokenResponse> RefreshAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default
    );
}

