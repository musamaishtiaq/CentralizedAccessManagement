namespace CentralizedAccessManagement.Application.Contracts.Auth;

public sealed record TokenResponse(
    string Jwt,
    DateTime JwtExpiryDate,
    string RefreshToken,
    DateTime RefreshTokenExpiryDate
);

