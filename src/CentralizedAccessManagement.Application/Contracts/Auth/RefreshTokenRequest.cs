namespace CentralizedAccessManagement.Application.Contracts.Auth;

public sealed record RefreshTokenRequest(string CurrentJwt, string CurrentRefreshToken);

