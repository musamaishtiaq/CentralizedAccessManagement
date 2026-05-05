using CentralizedAccessManagement.Application.Constants;
using CentralizedAccessManagement.Application.Interfaces;
using CentralizedAccessManagement.Infrastructure.Identity;
using CentralizedAccessManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CentralizedAccessManagement.Infrastructure.Permissions;

public sealed class PermissionResolver : IPermissionResolver
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;

    public PermissionResolver(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager
    )
    {
        _db = db;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public async Task<IReadOnlyCollection<string>> GetUserPermissionsForAppAsync(
        Guid userId,
        string appKey,
        CancellationToken cancellationToken = default
    )
    {
        if (string.IsNullOrWhiteSpace(appKey))
        {
            return Array.Empty<string>();
        }

        var app = await _db.Applications.AsNoTracking()
            .FirstOrDefaultAsync(x => x.AppKey == appKey && x.IsActive, cancellationToken);

        if (app is null)
        {
            return Array.Empty<string>();
        }

        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return Array.Empty<string>();
        }

        var roleNames = await _userManager.GetRolesAsync(user);

        var permValues = new HashSet<string>(StringComparer.Ordinal);

        foreach (var roleName in roleNames)
        {
            var role = await _roleManager.FindByNameAsync(roleName);
            if (role is null)
            {
                continue;
            }

            var claims = await _roleManager.GetClaimsAsync(role);
            foreach (var claim in claims)
            {
                if (string.Equals(claim.Type, ClaimConstants.Permission, StringComparison.Ordinal)
                    && !string.IsNullOrWhiteSpace(claim.Value))
                {
                    permValues.Add(claim.Value);
                }
            }
        }

        if (permValues.Count == 0)
        {
            return Array.Empty<string>();
        }

        // Enforce catalog membership for the requested app to prevent leaking random claims.
        var allowed = await _db.Permissions.AsNoTracking()
            .Where(p => p.AppId == app.Id && permValues.Contains(p.Name))
            .Select(p => p.Name)
            .ToListAsync(cancellationToken);

        return allowed;
    }
}

