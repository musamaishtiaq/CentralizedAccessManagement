using CentralizedAccessManagement.Application.Constants;
using CentralizedAccessManagement.Application.Contracts.Admin;
using CentralizedAccessManagement.Web.Areas.Administration.ViewModels.Roles;
using CentralizedAccessManagement.Web.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CentralizedAccessManagement.Web.Areas.Administration.Controllers;

[Area(nameof(Administration))]
[Authorize]
public sealed class RolesController : Controller
{
    private readonly ICentralizedAccessManagementApi _api;

    public RolesController(ICentralizedAccessManagementApi api)
    {
        _api = api;
    }

    [HttpGet]
    [ShouldHavePermission(CamPermissions.CamAction.View, CamPermissions.CamFeature.Roles)]
    public async Task<IActionResult> Index(
        [FromQuery] string? appKey,
        CancellationToken cancellationToken)
    {
        var resolvedAppKey = string.IsNullOrWhiteSpace(appKey) ? "CAM" : appKey.Trim();

        var roles = await _api.GetRolesAsync(cancellationToken);

        return View(
            new RolesIndexViewModel
            {
                AppKey = resolvedAppKey,
                Roles = roles.OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToList(),
                SelectedRoleId = null,
                SelectedRoleName = null,
                AllPermissions = Array.Empty<PermissionResponse>(),
                SelectedPermissions = Array.Empty<string>(),
            }
        );
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ShouldHavePermission(CamPermissions.CamAction.Create, CamPermissions.CamFeature.Roles)]
    public async Task<IActionResult> Create(
        [FromForm] string? appKey,
        [FromForm] string name,
        CancellationToken cancellationToken)
    {
        await _api.CreateRoleAsync(new CreateRoleRequest(name), cancellationToken);
        return RedirectToAction(nameof(Index), new { appKey });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ShouldHavePermission(CamPermissions.CamAction.Edit, CamPermissions.CamFeature.Roles)]
    public async Task<IActionResult> Update(
        [FromForm] string? appKey,
        [FromForm] Guid roleId,
        [FromForm] string name,
        CancellationToken cancellationToken)
    {
        if (roleId == Guid.Empty)
        {
            return RedirectToAction(nameof(Index), new { appKey });
        }

        await _api.UpdateRoleAsync(roleId, new UpdateRoleRequest(name), cancellationToken);
        return RedirectToAction(nameof(Index), new { appKey });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ShouldHavePermission(CamPermissions.CamAction.Delete, CamPermissions.CamFeature.Roles)]
    public async Task<IActionResult> Delete(
        [FromForm] string? appKey,
        [FromForm] Guid roleId,
        CancellationToken cancellationToken)
    {
        if (roleId == Guid.Empty)
        {
            return RedirectToAction(nameof(Index), new { appKey });
        }

        await _api.DeleteRoleAsync(roleId, cancellationToken);
        return RedirectToAction(nameof(Index), new { appKey });
    }

    [HttpGet]
    [ShouldHavePermission(CamPermissions.CamAction.Permissions, CamPermissions.CamFeature.Roles)]
    public async Task<IActionResult> Permissions(
        [FromQuery] string? appKey,
        [FromQuery] Guid roleId,
        CancellationToken cancellationToken)
    {
        if (roleId == Guid.Empty)
        {
            return RedirectToAction(nameof(Index), new { appKey });
        }

        var resolvedAppKey = string.IsNullOrWhiteSpace(appKey) ? "CAM" : appKey.Trim();

        var roles = await _api.GetRolesAsync(cancellationToken);
        var role = roles.FirstOrDefault(r => r.Id == roleId);
        if (role is null)
        {
            return RedirectToAction(nameof(Index), new { appKey = resolvedAppKey });
        }

        var allPermissions = await _api.GetPermissionsForAppAsync(resolvedAppKey, cancellationToken);
        var selectedPerms = await _api.GetRolePermissionsAsync(roleId, cancellationToken);

        return View(
            new RolesIndexViewModel
            {
                AppKey = resolvedAppKey,
                Roles = roles.OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToList(),
                SelectedRoleId = roleId,
                SelectedRoleName = role.Name,
                AllPermissions = allPermissions,
                SelectedPermissions = new HashSet<string>(selectedPerms, StringComparer.Ordinal),
            }
        );
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ShouldHavePermission(CamPermissions.CamAction.Permissions, CamPermissions.CamFeature.Roles)]
    public async Task<IActionResult> Permissions(UpdateRolePermissionsForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return RedirectToAction(nameof(Permissions), new { appKey = form.AppKey, roleId = form.RoleId });
        }

        var perms = (form.Permissions ?? new List<string>())
            .Select(p => p?.Trim())
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(p => p!)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        await _api.UpdateRolePermissionsAsync(
            form.RoleId,
            new UpdateRolePermissionsRequest(form.AppKey, perms),
            cancellationToken
        );

        return RedirectToAction(nameof(Permissions), new { appKey = form.AppKey, roleId = form.RoleId });
    }
}

