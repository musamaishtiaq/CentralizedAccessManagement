namespace CentralizedAccessManagement.Infrastructure.Auth;

public sealed class JwtSettings
{
    public required string Issuer { get; init; }

    public required string Secret { get; init; }

    public int AccessTokenExpiryMinutes { get; init; } = 60;

    public int RefreshTokenExpiryDays { get; init; } = 7;
}

