namespace CentralizedAccessManagement.Web.Services;

public interface ITokenProvider
{
    void SetToken(string token);
    string? GetToken();
    void ClearToken();

    void SetRefreshToken(string refreshToken, DateTime expiryDateUtc);
    string? GetRefreshToken();
    DateTime? GetRefreshTokenExpiryDateUtc();
    void ClearRefreshToken();
}

