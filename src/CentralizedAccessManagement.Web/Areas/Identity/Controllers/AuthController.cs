using CentralizedAccessManagement.Application.Contracts.Auth;
using CentralizedAccessManagement.Web.Areas.Identity.ViewModels.Auth;
using CentralizedAccessManagement.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Refit;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;

namespace CentralizedAccessManagement.Web.Areas.Identity.Controllers;

[Area(nameof(Identity))]
public sealed class AuthController : Controller
{
    private readonly ICentralizedAccessManagementApi _api;
    private readonly ITokenProvider _tokenProvider;

    public AuthController(ICentralizedAccessManagementApi api, ITokenProvider tokenProvider)
    {
        _api = api;
        _tokenProvider = tokenProvider;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login([FromQuery] string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(
        LoginViewModel model,
        [FromQuery] string? returnUrl = null,
        CancellationToken cancellationToken = default)
    {
        returnUrl ??= Url.Content("~/");

        if (!ModelState.IsValid)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View(model);
        }

        try
        {
            var tokenResponse = await _api.LoginAsync(
                new TokenRequest(model.UserName, model.Password, model.AppKey),
                cancellationToken
            );

            if (string.IsNullOrWhiteSpace(tokenResponse.Jwt))
            {
                ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                ViewData["ReturnUrl"] = returnUrl;
                return View(model);
            }

            await SignInFromJwtAsync(tokenResponse.Jwt, cancellationToken);
            _tokenProvider.SetToken(tokenResponse.Jwt);
            _tokenProvider.SetRefreshToken(tokenResponse.RefreshToken, tokenResponse.RefreshTokenExpiryDate);

            return LocalRedirect(returnUrl);
        }
        catch (ApiException ex)
        {
            var message = TryExtractApiMessage(ex.Content) ?? "Login failed.";
            ModelState.AddModelError(string.Empty, message);
            ViewData["ReturnUrl"] = returnUrl;
            return View(model);
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewData["ReturnUrl"] = returnUrl;
            return View(model);
        }
    }

    private static string? TryExtractApiMessage(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(content);
            if (doc.RootElement.ValueKind == JsonValueKind.Object
                && doc.RootElement.TryGetProperty("message", out var msg)
                && msg.ValueKind == JsonValueKind.String)
            {
                return msg.GetString();
            }
        }
        catch
        {
            // Ignore parse failures and fall back to null.
        }

        return null;
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken = default)
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        _tokenProvider.ClearToken();
        _tokenProvider.ClearRefreshToken();
        return RedirectToAction(nameof(Login), "Auth", new { area = nameof(Identity) });
    }

    private async Task SignInFromJwtAsync(string jwt, CancellationToken cancellationToken)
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
            var emailClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Email)?.Value;
            if (!string.IsNullOrWhiteSpace(emailClaim))
            {
                identity.AddClaim(new Claim(ClaimTypes.Name, emailClaim));
            }
        }

        var principal = new ClaimsPrincipal(identity);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties()
        );
    }
}

