using CentralizedAccessManagement.Domain.Entities;
using CentralizedAccessManagement.Infrastructure.Identity;
using CentralizedAccessManagement.Infrastructure.Persistence;
using CentralizedAccessManagement.Application.Constants;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Security.Claims;

namespace CentralizedAccessManagement.Infrastructure.Seeding;

public sealed class DatabaseSeeder
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly SeedSettings _seed;

    public DatabaseSeeder(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        IOptions<SeedSettings> seedOptions
    )
    {
        _db = db;
        _userManager = userManager;
        _roleManager = roleManager;
        _seed = seedOptions.Value;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await _db.Database.MigrateAsync(cancellationToken);

        await SeedAppsAsync(cancellationToken);
        await SeedCentralizedAccessManagementPermissionsAsync(cancellationToken);
        await SeedCamPermissionsAsync(cancellationToken);
        await SeedDefaultRolesAsync(cancellationToken);
        await SeedUsersAsync(cancellationToken);
    }

    private async Task SeedAppsAsync(CancellationToken cancellationToken)
    {
        foreach (var app in _seed.DefaultApps)
        {
            var existing = await _db.Applications.FirstOrDefaultAsync(
                x => x.AppKey == app.AppKey,
                cancellationToken
            );

            if (existing is not null)
            {
                if (!existing.IsActive)
                {
                    existing.IsActive = true;
                }

                if (!string.Equals(existing.Audience, app.Audience, StringComparison.Ordinal))
                {
                    existing.Audience = app.Audience;
                }

                continue;
            }

            await _db.Applications.AddAsync(
                new ApplicationEntity
                {
                    AppKey = app.AppKey,
                    Audience = app.Audience,
                    IsActive = true,
                },
                cancellationToken
            );
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private static readonly IReadOnlyList<string> LegacyCentralizedAccessManagementPermissionNames =
    [
        "Admin",
        "Administration.Users.ManageRoles",
        "Administration.Roles.ManagePermissions",
    ];

    private async Task SeedCentralizedAccessManagementPermissionsAsync(CancellationToken cancellationToken)
    {
        const string camAppKey = "CentralizedAccessManagement";

        var app = await _db.Applications.FirstOrDefaultAsync(
            x => x.AppKey == camAppKey && x.IsActive,
            cancellationToken
        );

        if (app is null)
        {
            // App is expected to be created via SeedAppsAsync.
            return;
        }

        var existingNames = await _db.Permissions.AsNoTracking()
            .Where(p => p.AppId == app.Id)
            .Select(p => p.Name)
            .ToListAsync(cancellationToken);

        var existingSet = new HashSet<string>(existingNames, StringComparer.Ordinal);

        var desired = CentralizedAccessManagementPermissions.All;
        var desiredNames = new HashSet<string>(desired.Select(p => p.Name), StringComparer.Ordinal);

        foreach (var p in desired)
        {
            if (existingSet.Contains(p.Name))
            {
                continue;
            }

            await _db.Permissions.AddAsync(
                new PermissionEntity
                {
                    AppId = app.Id,
                    Name = p.Name,
                    Group = p.Group,
                    Description = p.Description,
                },
                cancellationToken
            );
        }

        // Cleanup legacy rows if they exist and are not in use (safe & idempotent).
        var legacyRows = await _db.Permissions
            .Where(p => p.AppId == app.Id && LegacyCentralizedAccessManagementPermissionNames.Contains(p.Name))
            .ToListAsync(cancellationToken);

        if (legacyRows.Count > 0)
        {
            var inUse = new HashSet<string>(StringComparer.Ordinal);
            foreach (var role in _roleManager.Roles.ToList())
            {
                var claims = await _roleManager.GetClaimsAsync(role);
                foreach (var c in claims)
                {
                    if (string.Equals(c.Type, ClaimConstants.Permission, StringComparison.Ordinal)
                        && !string.IsNullOrWhiteSpace(c.Value))
                    {
                        inUse.Add(c.Value);
                    }
                }
            }

            foreach (var row in legacyRows)
            {
                if (!desiredNames.Contains(row.Name) && !inUse.Contains(row.Name))
                {
                    _db.Permissions.Remove(row);
                }
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedCamPermissionsAsync(CancellationToken cancellationToken)
    {
        const string camAppKey = "CAM";

        var app = await _db.Applications.FirstOrDefaultAsync(
            x => x.AppKey == camAppKey && x.IsActive,
            cancellationToken
        );

        if (app is null)
        {
            // App is expected to be created via SeedAppsAsync.
            return;
        }

        var existingNames = await _db.Permissions.AsNoTracking()
            .Where(p => p.AppId == app.Id)
            .Select(p => p.Name)
            .ToListAsync(cancellationToken);

        var existingSet = new HashSet<string>(existingNames, StringComparer.Ordinal);
        var desired = CamPermissions.Admin;

        foreach (var p in desired)
        {
            if (existingSet.Contains(p.Name))
            {
                continue;
            }

            await _db.Permissions.AddAsync(
                new PermissionEntity
                {
                    AppId = app.Id,
                    Name = p.Name,
                    Group = p.Group,
                    Description = p.Description,
                },
                cancellationToken
            );
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedDefaultRolesAsync(CancellationToken cancellationToken)
    {
        var defaultRoles = new[] { "SuperAdmin", "Basic" };

        foreach (var roleName in defaultRoles)
        {
            if (!await _roleManager.RoleExistsAsync(roleName))
            {
                await _roleManager.CreateAsync(new ApplicationRole { Name = roleName });
            }
        }

        var superAdminRole = await _roleManager.FindByNameAsync("SuperAdmin");

        if (superAdminRole is not null)
        {
            await EnsureRoleHasPermissionsAsync(superAdminRole, CentralizedAccessManagementPermissions.All.Select(p => p.Name), cancellationToken);
            await EnsureRoleHasPermissionsAsync(superAdminRole, CamPermissions.Admin.Select(p => p.Name), cancellationToken);
        }
    }

    private async Task EnsureRoleHasPermissionsAsync(
        ApplicationRole role,
        IEnumerable<string> permissions,
        CancellationToken cancellationToken)
    {
        var desired = new HashSet<string>(permissions.Where(p => !string.IsNullOrWhiteSpace(p)), StringComparer.Ordinal);

        var claims = await _roleManager.GetClaimsAsync(role);
        var existing = new HashSet<string>(
            claims
                .Where(c => string.Equals(c.Type, ClaimConstants.Permission, StringComparison.Ordinal))
                .Select(c => c.Value)
                .Where(v => !string.IsNullOrWhiteSpace(v)),
            StringComparer.Ordinal
        );

        foreach (var p in desired)
        {
            if (existing.Contains(p))
            {
                continue;
            }

            await _roleManager.AddClaimAsync(role, new Claim(ClaimConstants.Permission, p));
        }
    }

    private async Task SeedUsersAsync(CancellationToken cancellationToken)
    {
        await EnsureUserInRoleAsync(
            email: _seed.SuperAdminEmail,
            password: _seed.SuperAdminPassword,
            roleName: "SuperAdmin",
            cancellationToken
        );

        await EnsureUserInRoleAsync(
            email: _seed.BasicUserEmail,
            password: _seed.BasicUserPassword,
            roleName: "Basic",
            cancellationToken
        );
    }

    private async Task EnsureUserInRoleAsync(
        string email,
        string password,
        string roleName,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        var desiredUserName = DeriveUserNameFromEmail(email);

        static InvalidOperationException CreateUserNameCollision(string email, string desiredUserName, ApplicationUser existingUser) =>
            new InvalidOperationException(
                $"Seed user '{email}' maps to username '{desiredUserName}', but that username is already used by user '{existingUser.Email ?? existingUser.Id.ToString()}'."
            );

        var user = await _userManager.FindByEmailAsync(email);
        if (user is null)
        {
            var existingByName = await _userManager.FindByNameAsync(desiredUserName);
            if (existingByName is not null)
            {
                throw CreateUserNameCollision(email, desiredUserName, existingByName);
            }

            user = new ApplicationUser
            {
                UserName = desiredUserName,
                Email = email,
                EmailConfirmed = true,
            };

            var create = await _userManager.CreateAsync(user, password);
            if (!create.Succeeded)
            {
                var errors = string.Join("; ", create.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed to create seed user '{email}': {errors}");
            }
        }
        else if (!string.Equals(user.UserName, desiredUserName, StringComparison.Ordinal))
        {
            var existingByName = await _userManager.FindByNameAsync(desiredUserName);
            if (existingByName is not null && existingByName.Id != user.Id)
            {
                throw CreateUserNameCollision(email, desiredUserName, existingByName);
            }

            user.UserName = desiredUserName;

            var update = await _userManager.UpdateAsync(user);
            if (!update.Succeeded)
            {
                var errors = string.Join("; ", update.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed to update seed user '{email}': {errors}");
            }
        }

        var roles = await _userManager.GetRolesAsync(user);
        if (!roles.Contains(roleName, StringComparer.Ordinal))
        {
            await _userManager.AddToRoleAsync(user, roleName);
        }
    }

    private static string DeriveUserNameFromEmail(string email)
    {
        var trimmed = email.Trim();
        var at = trimmed.IndexOf('@', StringComparison.Ordinal);
        if (at <= 0)
        {
            return trimmed;
        }

        var localPart = trimmed[..at].Trim();
        return string.IsNullOrWhiteSpace(localPart) ? trimmed : localPart;
    }
}

