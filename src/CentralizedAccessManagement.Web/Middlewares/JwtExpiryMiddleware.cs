using CentralizedAccessManagement.Web.Services;
using Microsoft.AspNetCore.Authentication;
using System.IdentityModel.Tokens.Jwt;

namespace CentralizedAccessManagement.Web.Middlewares;

public sealed class JwtExpiryMiddleware
{
    private readonly RequestDelegate _next;

    public JwtExpiryMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var tokenProvider = context.RequestServices.GetRequiredService<ITokenProvider>();

        var token = tokenProvider.GetToken();
        var refreshToken = tokenProvider.GetRefreshToken();
        var refreshTokenExpiry = tokenProvider.GetRefreshTokenExpiryDateUtc();

        if (!string.IsNullOrWhiteSpace(token))
        {
            var handler = new JwtSecurityTokenHandler();
            var jwtToken = handler.ReadJwtToken(token);
            if (jwtToken.ValidTo < DateTime.UtcNow)
            {
                if (string.IsNullOrWhiteSpace(refreshToken)
                    || !refreshTokenExpiry.HasValue
                    || refreshTokenExpiry.Value <= DateTime.UtcNow)
                {
                    await context.SignOutAsync();
                    tokenProvider.ClearToken();
                    tokenProvider.ClearRefreshToken();
                    context.Response.Redirect("/Identity/Auth/Login");
                    return;
                }
            }
        }

        await _next(context);
    }
}

