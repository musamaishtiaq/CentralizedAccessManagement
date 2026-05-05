using CentralizedAccessManagement.Application.Contracts.Auth;
using CentralizedAccessManagement.Application.Interfaces;
using CentralizedAccessManagement.Domain.Entities;
using CentralizedAccessManagement.Infrastructure.Identity;
using CentralizedAccessManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace CentralizedAccessManagement.Infrastructure.Auth;

public sealed class TokenService : ITokenService
{
    private const string DefaultAppKey = "CAM";

    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IPermissionResolver _permissionResolver;
    private readonly JwtSettings _jwtSettings;

    public TokenService(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        IPermissionResolver permissionResolver,
        IOptions<JwtSettings> jwtOptions
    )
    {
        _db = db;
        _userManager = userManager;
        _permissionResolver = permissionResolver;
        _jwtSettings = jwtOptions.Value;
    }

    public async Task<TokenResponse> LoginAsync(
        TokenRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var clientId = request.ClientId?.Trim();
        var appKey = string.IsNullOrWhiteSpace(clientId)
            ? (string.IsNullOrWhiteSpace(request.AppKey) ? DefaultAppKey : request.AppKey.Trim())
            : clientId;

        var app = await _db.Applications
            .FirstOrDefaultAsync(
                x => x.AppKey == appKey && x.IsActive,
                cancellationToken
            );

        if (app is null)
        {
            throw new InvalidOperationException($"Unknown or inactive app '{appKey}'.");
        }

        var user = await _userManager.FindByNameAsync(request.UserName);
        if (user is null)
        {
            user = await _userManager.FindByEmailAsync(request.UserName);
        }

        if (user is null)
        {
            throw new InvalidOperationException("Invalid credentials.");
        }

        var ok = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!ok)
        {
            throw new InvalidOperationException("Invalid credentials.");
        }

        var perms = await _permissionResolver.GetUserPermissionsForAppAsync(
            user.Id,
            appKey,
            cancellationToken
        );

        var roles = (await _userManager.GetRolesAsync(user)).ToArray();
        var (jwt, jwtExpiry) = CreateJwt(user, app, roles, perms);
        var (refreshToken, refreshExpiry) = await CreateAndPersistRefreshTokenAsync(
            user.Id,
            app.Id,
            cancellationToken
        );

        return new TokenResponse(jwt, jwtExpiry, refreshToken, refreshExpiry);
    }

    public async Task<TokenResponse> RefreshAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default
    )
    {
        if (string.IsNullOrWhiteSpace(request.CurrentJwt) || string.IsNullOrWhiteSpace(request.CurrentRefreshToken))
        {
            throw new InvalidOperationException("CurrentJwt and CurrentRefreshToken are required.");
        }

        var handler = new JwtSecurityTokenHandler();
        JwtSecurityToken jwt;
        try
        {
            jwt = handler.ReadJwtToken(request.CurrentJwt);
        }
        catch
        {
            throw new InvalidOperationException("Invalid JWT.");
        }

        var sub = jwt.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Sub)?.Value;
        if (!Guid.TryParse(sub, out var userId) || userId == Guid.Empty)
        {
            throw new InvalidOperationException("Invalid JWT subject.");
        }

        var audience = jwt.Audiences?.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(audience))
        {
            throw new InvalidOperationException("JWT audience is missing.");
        }

        var app = await _db.Applications
            .FirstOrDefaultAsync(x => x.Audience == audience && x.IsActive, cancellationToken);

        if (app is null)
        {
            throw new InvalidOperationException("Unknown or inactive app.");
        }

        var now = DateTime.UtcNow;
        var stored = await _db.RefreshTokens
            .FirstOrDefaultAsync(x => x.Token == request.CurrentRefreshToken, cancellationToken);

        if (stored is null)
        {
            throw new InvalidOperationException("Invalid refresh token.");
        }

        if (stored.UserId != userId || stored.AppId != app.Id)
        {
            throw new InvalidOperationException("Refresh token does not match the requested user/app.");
        }

        if (stored.RevokedAt != null)
        {
            throw new InvalidOperationException("Refresh token is revoked.");
        }

        if (stored.ExpiresAt <= now)
        {
            throw new InvalidOperationException("Refresh token is expired.");
        }

        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            throw new InvalidOperationException("User not found.");
        }

        var perms = await _permissionResolver.GetUserPermissionsForAppAsync(
            user.Id,
            app.AppKey,
            cancellationToken
        );

        var roles = (await _userManager.GetRolesAsync(user)).ToArray();
        var (newJwt, jwtExpiry) = CreateJwt(user, app, roles, perms);
        var newRefreshToken = CreateSecureToken();
        var refreshExpiry = now.AddDays(_jwtSettings.RefreshTokenExpiryDays);

        stored.RevokedAt = now;
        stored.ReplacedByToken = newRefreshToken;

        await _db.RefreshTokens.AddAsync(
            new RefreshTokenEntity
            {
                UserId = userId,
                AppId = app.Id,
                Token = newRefreshToken,
                CreatedAt = now,
                ExpiresAt = refreshExpiry,
            },
            cancellationToken
        );

        await _db.SaveChangesAsync(cancellationToken);

        return new TokenResponse(newJwt, jwtExpiry, newRefreshToken, refreshExpiry);
    }

    private (string Jwt, DateTime JwtExpiryUtc) CreateJwt(
        ApplicationUser user,
        ApplicationEntity app,
        IReadOnlyCollection<string> roles,
        IReadOnlyCollection<string> permissions
    )
    {
        if (string.IsNullOrWhiteSpace(_jwtSettings.Secret))
        {
            throw new InvalidOperationException("JWT secret is not configured.");
        }

        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(_jwtSettings.AccessTokenExpiryMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Iss, _jwtSettings.Issuer),
            new(JwtRegisteredClaimNames.Aud, app.Audience),
            new(CentralizedAccessManagement.Application.Constants.ClaimConstants.App, app.AppKey),
        };

        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            claims.Add(new Claim(JwtRegisteredClaimNames.Email, user.Email));
        }

        foreach (var r in roles.Where(x => !string.IsNullOrWhiteSpace(x)))
        {
            claims.Add(new Claim(CentralizedAccessManagement.Application.Constants.ClaimConstants.Role, r));
        }

        foreach (var p in permissions)
        {
            claims.Add(
                new Claim(CentralizedAccessManagement.Application.Constants.ClaimConstants.Permission, p)
            );
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: app.Audience,
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: creds
        );

        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }

    private async Task<(string Token, DateTime ExpiresAtUtc)> CreateAndPersistRefreshTokenAsync(
        Guid userId,
        Guid appId,
        CancellationToken cancellationToken
    )
    {
        var now = DateTime.UtcNow;
        var expires = now.AddDays(_jwtSettings.RefreshTokenExpiryDays);
        var token = CreateSecureToken();

        // Revoke any existing active refresh tokens for this user/app.
        var activeTokens = await _db.RefreshTokens
            .Where(x =>
                x.UserId == userId
                && x.AppId == appId
                && x.RevokedAt == null
                && x.ExpiresAt > now
            )
            .ToListAsync(cancellationToken);

        foreach (var t in activeTokens)
        {
            t.RevokedAt = now;
            t.ReplacedByToken = token;
        }

        await _db.RefreshTokens.AddAsync(
            new RefreshTokenEntity
            {
                UserId = userId,
                AppId = appId,
                Token = token,
                CreatedAt = now,
                ExpiresAt = expires,
            },
            cancellationToken
        );

        await _db.SaveChangesAsync(cancellationToken);

        return (token, expires);
    }

    private static string CreateSecureToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Base64UrlEncoder.Encode(bytes);
    }
}

