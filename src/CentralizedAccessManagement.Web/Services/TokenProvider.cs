using CentralizedAccessManagement.Web.Constants;
using Microsoft.AspNetCore.Http;

namespace CentralizedAccessManagement.Web.Services;

public sealed class TokenProvider : ITokenProvider
{
    private readonly IHttpContextAccessor _contextAccessor;

    public TokenProvider(IHttpContextAccessor contextAccessor)
    {
        _contextAccessor = contextAccessor;
    }

    public void SetToken(string token)
    {
        _contextAccessor.HttpContext?.Response.Cookies.Append(CookieConstants.TokenCookie, token);
    }

    public string? GetToken()
    {
        if (_contextAccessor.HttpContext?.Request.Cookies.TryGetValue(CookieConstants.TokenCookie, out var token) != true)
        {
            return null;
        }

        return string.IsNullOrWhiteSpace(token) ? null : token;
    }

    public void ClearToken()
    {
        _contextAccessor.HttpContext?.Response.Cookies.Delete(CookieConstants.TokenCookie);
    }

    public void SetRefreshToken(string refreshToken, DateTime expiryDateUtc)
    {
        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = false,
            SameSite = SameSiteMode.Lax,
            Expires = expiryDateUtc,
        };

        _contextAccessor.HttpContext?.Response.Cookies.Append(
            CookieConstants.RefreshTokenCookie,
            refreshToken,
            cookieOptions
        );

        _contextAccessor.HttpContext?.Response.Cookies.Append(
            CookieConstants.RefreshTokenExpiryCookie,
            expiryDateUtc.ToString("O"),
            cookieOptions
        );
    }

    public string? GetRefreshToken()
    {
        if (_contextAccessor.HttpContext?.Request.Cookies.TryGetValue(CookieConstants.RefreshTokenCookie, out var refreshToken) != true)
        {
            return null;
        }

        return string.IsNullOrWhiteSpace(refreshToken) ? null : refreshToken;
    }

    public DateTime? GetRefreshTokenExpiryDateUtc()
    {
        if (_contextAccessor.HttpContext?.Request.Cookies.TryGetValue(CookieConstants.RefreshTokenExpiryCookie, out var expiryDateString) != true)
        {
            return null;
        }

        if (DateTime.TryParse(expiryDateString, out var expiry))
        {
            return expiry.Kind == DateTimeKind.Utc ? expiry : expiry.ToUniversalTime();
        }

        return null;
    }

    public void ClearRefreshToken()
    {
        _contextAccessor.HttpContext?.Response.Cookies.Delete(CookieConstants.RefreshTokenCookie);
        _contextAccessor.HttpContext?.Response.Cookies.Delete(CookieConstants.RefreshTokenExpiryCookie);
    }
}

