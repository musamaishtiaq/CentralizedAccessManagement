using CentralizedAccessManagement.Application.Contracts.Auth;
using CentralizedAccessManagement.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Json;
using System.Security.Claims;

namespace CentralizedAccessManagement.Web.Handlers;

public sealed class JwtExpiryHandler : DelegatingHandler
{
    private readonly ITokenProvider _tokenProvider;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<JwtExpiryHandler> _logger;
    private static readonly SemaphoreSlim RefreshSemaphore = new(1, 1);

    public JwtExpiryHandler(
        ITokenProvider tokenProvider,
        IHttpContextAccessor httpContextAccessor,
        IHttpClientFactory httpClientFactory,
        ILogger<JwtExpiryHandler> logger)
    {
        _tokenProvider = tokenProvider ?? throw new ArgumentNullException(nameof(tokenProvider));
        _httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var excludedPaths = new[]
        {
            "/api/v1/token/login",
            "/api/v1/token/refresh-token",
        };

        var requestPath = request.RequestUri?.AbsolutePath ?? string.Empty;
        var isExcluded = excludedPaths.Any(path => requestPath.Equals(path, StringComparison.OrdinalIgnoreCase));

        if (!isExcluded)
        {
            var token = _tokenProvider.GetToken();
            if (!string.IsNullOrWhiteSpace(token))
            {
                var handler = new JwtSecurityTokenHandler();
                var jwtToken = handler.ReadJwtToken(token);
                var timeUntilExpiry = jwtToken.ValidTo - DateTime.UtcNow;

                if (timeUntilExpiry.TotalMinutes < 5)
                {
                    var refreshed = await RefreshTokenIfNeededAsync(cancellationToken);
                    if (!string.IsNullOrWhiteSpace(refreshed))
                    {
                        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", refreshed);
                    }
                }
            }
        }

        return await base.SendAsync(request, cancellationToken);
    }

    private async Task<string?> RefreshTokenIfNeededAsync(CancellationToken cancellationToken)
    {
        var refreshToken = _tokenProvider.GetRefreshToken();
        var refreshTokenExpiry = _tokenProvider.GetRefreshTokenExpiryDateUtc();

        if (string.IsNullOrWhiteSpace(refreshToken) || !refreshTokenExpiry.HasValue || refreshTokenExpiry.Value <= DateTime.UtcNow)
        {
            _logger.LogWarning("No valid refresh token available.");
            return null;
        }

        await RefreshSemaphore.WaitAsync(cancellationToken);
        try
        {
            var currentToken = _tokenProvider.GetToken();
            if (string.IsNullOrWhiteSpace(currentToken))
            {
                return null;
            }

            var context = _httpContextAccessor.HttpContext;
            if (context is null)
            {
                _logger.LogWarning("HttpContext is null, cannot refresh token.");
                return null;
            }

            var client = _httpClientFactory.CreateClient("TokenRefresh");
            var refreshRequest = new RefreshTokenRequest(CurrentJwt: currentToken, CurrentRefreshToken: refreshToken);

            using var response = await client.PostAsJsonAsync("/api/v1/token/refresh-token", refreshRequest, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Token refresh failed in handler. Status: {StatusCode}", response.StatusCode);
                return null;
            }

            var tokenResponse = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken: cancellationToken);
            if (tokenResponse is null || string.IsNullOrWhiteSpace(tokenResponse.Jwt))
            {
                _logger.LogWarning("Token refresh returned empty payload.");
                return null;
            }

            _tokenProvider.SetToken(tokenResponse.Jwt);
            _tokenProvider.SetRefreshToken(tokenResponse.RefreshToken, tokenResponse.RefreshTokenExpiryDate);

            await UpdateAuthenticationClaimsAsync(context, tokenResponse.Jwt);

            _logger.LogInformation("JWT token refreshed successfully in handler.");
            return tokenResponse.Jwt;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while refreshing token in handler.");
            return null;
        }
        finally
        {
            RefreshSemaphore.Release();
        }
    }

    private static async Task UpdateAuthenticationClaimsAsync(HttpContext context, string jwt)
    {
        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(jwt);
        var identity = new ClaimsIdentity(CookieAuthenticationDefaults.AuthenticationScheme);

        foreach (var claim in jwtToken.Claims)
        {
            identity.AddClaim(new Claim(claim.Type, claim.Value));
        }

        if (!identity.HasClaim(c => c.Type == ClaimTypes.Name))
        {
            var emailClaim = jwtToken.Claims.FirstOrDefault(u => u.Type == JwtRegisteredClaimNames.Email)?.Value;
            if (!string.IsNullOrWhiteSpace(emailClaim))
            {
                identity.AddClaim(new Claim(ClaimTypes.Name, emailClaim));
            }
        }

        var principal = new ClaimsPrincipal(identity);
        await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
    }
}

