using CentralizedAccessManagement.Application.Constants;
using CentralizedAccessManagement.Application.Contracts.Admin;
using CentralizedAccessManagement.Web.Areas.Administration.ViewModels.Users;
using CentralizedAccessManagement.Web.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CentralizedAccessManagement.Web.Areas.Administration.Controllers;

[Area(nameof(Administration))]
[Authorize]
public sealed class UsersController : Controller
{
    private readonly ICentralizedAccessManagementApi _api;

    public UsersController(ICentralizedAccessManagementApi api)
    {
        _api = api;
    }

    [HttpGet]
    [ShouldHavePermission(CamPermissions.CamAction.View, CamPermissions.CamFeature.Users)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var users = await _api.GetUsersAsync(cancellationToken);
        var roles = await _api.GetRolesAsync(cancellationToken);

        return View(
            new UsersIndexViewModel
            {
                Users = users.OrderBy(u => u.Email ?? u.UserName, StringComparer.OrdinalIgnoreCase).ToList(),
                Roles = roles.OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToList(),
                UserRolesByUserId = new Dictionary<Guid, IReadOnlyCollection<string>>(),
            }
        );
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ShouldHavePermission(CamPermissions.CamAction.Create, CamPermissions.CamFeature.Users)]
    public async Task<IActionResult> Create(
        [FromForm] string userName,
        [FromForm] string email,
        [FromForm] string password,
        CancellationToken cancellationToken)
    {
        await _api.CreateUserAsync(new CreateUserRequest(userName, email, password), cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ShouldHavePermission(CamPermissions.CamAction.Edit, CamPermissions.CamFeature.Users)]
    public async Task<IActionResult> Update(
        [FromForm] Guid userId,
        [FromForm] string userName,
        [FromForm] string email,
        CancellationToken cancellationToken)
    {
        if (userId == Guid.Empty)
        {
            return RedirectToAction(nameof(Index));
        }

        await _api.UpdateUserAsync(userId, new UpdateUserRequest(userName, email), cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ShouldHavePermission(CamPermissions.CamAction.Delete, CamPermissions.CamFeature.Users)]
    public async Task<IActionResult> Delete([FromForm] Guid userId, CancellationToken cancellationToken)
    {
        if (userId == Guid.Empty)
        {
            return RedirectToAction(nameof(Index));
        }

        await _api.DeleteUserAsync(userId, cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [ShouldHavePermission(CamPermissions.CamAction.Roles, CamPermissions.CamFeature.Users)]
    public async Task<IActionResult> Roles([FromQuery] Guid userId, CancellationToken cancellationToken)
    {
        if (userId == Guid.Empty)
        {
            return RedirectToAction(nameof(Index));
        }

        var users = await _api.GetUsersAsync(cancellationToken);
        var user = users.FirstOrDefault(u => u.Id == userId);
        if (user is null)
        {
            return RedirectToAction(nameof(Index));
        }

        var roles = await _api.GetRolesAsync(cancellationToken);
        var current = await _api.GetUserRolesAsync(userId, cancellationToken);
        var currentSet = new HashSet<string>(current, StringComparer.Ordinal);

        var toggles = roles
            .Where(r => !string.IsNullOrWhiteSpace(r.Name))
            .OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
            .Select(r => new ManageUserRolesViewModel.UserRoleToggle
            {
                RoleName = r.Name!,
                Selected = currentSet.Contains(r.Name!),
            })
            .ToList();

        var title = $"{user.UserName ?? user.Email ?? "User"} ({user.Email ?? "-"}) - Roles";

        return View(
            new ManageUserRolesViewModel
            {
                UserId = userId,
                Title = title,
                UserRoles = toggles,
            }
        );
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ShouldHavePermission(CamPermissions.CamAction.Roles, CamPermissions.CamFeature.Users)]
    public async Task<IActionResult> Roles(ManageUserRolesViewModel form, CancellationToken cancellationToken)
    {
        if (form.UserId == Guid.Empty)
        {
            return RedirectToAction(nameof(Index));
        }

        var roles = (form.UserRoles ?? new List<ManageUserRolesViewModel.UserRoleToggle>())
            .Where(r => r.Selected)
            .Select(r => r.RoleName?.Trim())
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r!)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        await _api.UpdateUserRolesAsync(form.UserId, new UpdateUserRolesRequest(roles), cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ShouldHavePermission(CamPermissions.CamAction.Roles, CamPermissions.CamFeature.Users)]
    public async Task<IActionResult> UpdateRoles(UpdateUserRolesForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return RedirectToAction(nameof(Index));
        }

        var roles = (form.Roles ?? new List<string>())
            .Select(r => r?.Trim())
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r!)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        await _api.UpdateUserRolesAsync(form.UserId, new UpdateUserRolesRequest(roles), cancellationToken);
        return RedirectToAction(nameof(Index));
    }
}

