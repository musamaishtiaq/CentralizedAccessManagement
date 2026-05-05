using CentralizedAccessManagement.Application.Constants;
using CentralizedAccessManagement.Application.Contracts.Admin;
using CentralizedAccessManagement.Infrastructure.Identity;
using CentralizedAccessManagement.Infrastructure.Persistence;
using CentralizedAccessManagement.IdentityApi.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CentralizedAccessManagement.IdentityApi.Controllers.v1;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class RolesController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly RoleManager<ApplicationRole> _roleManager;

    public RolesController(ApplicationDbContext db, RoleManager<ApplicationRole> roleManager)
    {
        _db = db;
        _roleManager = roleManager;
    }

    [HttpGet("all")]
    [ShouldHavePermission(CamPermissions.CamAction.View, CamPermissions.CamFeature.Roles)]
    public ActionResult<IReadOnlyList<RoleResponse>> GetAll()
    {
        var roles = _roleManager.Roles
            .Select(r => new RoleResponse(r.Id, r.Name))
            .ToList();

        return Ok(roles.OrderBy(r => r.Name, StringComparer.Ordinal).ToList());
    }

    [HttpPost]
    [ShouldHavePermission(CamPermissions.CamAction.Create, CamPermissions.CamFeature.Roles)]
    public async Task<ActionResult<RoleResponse>> CreateAsync(
        [FromBody] CreateRoleRequest request,
        CancellationToken cancellationToken)
    {
        var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest(new { message = "Name is required." });
        }

        var role = new ApplicationRole { Name = name };
        var result = await _roleManager.CreateAsync(role);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            return BadRequest(new { message = errors });
        }

        return Ok(new RoleResponse(role.Id, role.Name));
    }

    [HttpPut("{roleId:guid}")]
    [ShouldHavePermission(CamPermissions.CamAction.Edit, CamPermissions.CamFeature.Roles)]
    public async Task<ActionResult<RoleResponse>> UpdateAsync(
        [FromRoute] Guid roleId,
        [FromBody] UpdateRoleRequest request,
        CancellationToken cancellationToken)
    {
        if (roleId == Guid.Empty)
        {
            return BadRequest(new { message = "roleId is required." });
        }

        var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest(new { message = "Name is required." });
        }

        var role = await _roleManager.FindByIdAsync(roleId.ToString());
        if (role is null)
        {
            return NotFound(new { message = "Role not found." });
        }

        role.Name = name;
        var result = await _roleManager.UpdateAsync(role);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            return BadRequest(new { message = errors });
        }

        return Ok(new RoleResponse(role.Id, role.Name));
    }

    [HttpDelete("{roleId:guid}")]
    [ShouldHavePermission(CamPermissions.CamAction.Delete, CamPermissions.CamFeature.Roles)]
    public async Task<IActionResult> DeleteAsync([FromRoute] Guid roleId, CancellationToken cancellationToken)
    {
        if (roleId == Guid.Empty)
        {
            return BadRequest(new { message = "roleId is required." });
        }

        var role = await _roleManager.FindByIdAsync(roleId.ToString());
        if (role is null)
        {
            return NotFound(new { message = "Role not found." });
        }

        var claims = await _roleManager.GetClaimsAsync(role);
        foreach (var claim in claims)
        {
            await _roleManager.RemoveClaimAsync(role, claim);
        }

        var result = await _roleManager.DeleteAsync(role);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            return BadRequest(new { message = errors });
        }

        return Ok(new { message = "Role deleted." });
    }

    [HttpGet("{roleId:guid}/permissions")]
    [ShouldHavePermission(CamPermissions.CamAction.Permissions, CamPermissions.CamFeature.Roles)]
    public async Task<ActionResult<IReadOnlyList<string>>> GetRolePermissionsAsync(
        [FromRoute] Guid roleId,
        CancellationToken cancellationToken)
    {
        if (roleId == Guid.Empty)
        {
            return BadRequest(new { message = "roleId is required." });
        }

        var role = await _roleManager.FindByIdAsync(roleId.ToString());
        if (role is null)
        {
            return NotFound(new { message = "Role not found." });
        }

        var claims = await _roleManager.GetClaimsAsync(role);
        var perms = claims
            .Where(c => string.Equals(c.Type, ClaimConstants.Permission, StringComparison.Ordinal))
            .Select(c => c.Value)
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(v => v, StringComparer.Ordinal)
            .ToList();

        return Ok(perms);
    }

    [HttpPut("{roleId:guid}/permissions")]
    [ShouldHavePermission(CamPermissions.CamAction.Permissions, CamPermissions.CamFeature.Roles)]
    public async Task<IActionResult> UpdateRolePermissionsAsync(
        [FromRoute] Guid roleId,
        [FromBody] UpdateRolePermissionsRequest request,
        CancellationToken cancellationToken)
    {
        if (roleId == Guid.Empty)
        {
            return BadRequest(new { message = "roleId is required." });
        }

        if (string.IsNullOrWhiteSpace(request.AppKey))
        {
            return BadRequest(new { message = "AppKey is required." });
        }

        var role = await _roleManager.FindByIdAsync(roleId.ToString());
        if (role is null)
        {
            return NotFound(new { message = "Role not found." });
        }

        var app = await _db.Applications.AsNoTracking()
            .FirstOrDefaultAsync(a => a.AppKey == request.AppKey && a.IsActive, cancellationToken);

        if (app is null)
        {
            return BadRequest(new { message = $"Unknown or inactive app '{request.AppKey}'." });
        }

        var allowedNames = await _db.Permissions.AsNoTracking()
            .Where(p => p.AppId == app.Id)
            .Select(p => p.Name)
            .ToListAsync(cancellationToken);

        var allowedSet = new HashSet<string>(allowedNames, StringComparer.Ordinal);

        var incoming = (request.Permissions ?? Array.Empty<string>())
            .Select(p => p?.Trim())
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var invalid = incoming.Where(p => !allowedSet.Contains(p!)).ToList();
        if (invalid.Count > 0)
        {
            return BadRequest(new { message = $"Unknown permission(s) for app '{request.AppKey}': {string.Join(", ", invalid)}" });
        }

        var currentClaims = await _roleManager.GetClaimsAsync(role);
        var currentPermClaimsForApp = currentClaims
            .Where(c =>
                string.Equals(c.Type, ClaimConstants.Permission, StringComparison.Ordinal)
                && allowedSet.Contains(c.Value))
            .ToList();

        // Remove all current perm claims that belong to this app, then add the incoming set.
        foreach (var claim in currentPermClaimsForApp)
        {
            await _roleManager.RemoveClaimAsync(role, claim);
        }

        foreach (var perm in incoming)
        {
            await _roleManager.AddClaimAsync(role, new Claim(ClaimConstants.Permission, perm!));
        }

        return Ok(new { message = "Role permissions updated." });
    }
}

