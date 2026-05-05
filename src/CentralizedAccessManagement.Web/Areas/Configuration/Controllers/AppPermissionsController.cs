using CentralizedAccessManagement.Application.Contracts.Apps;
using CentralizedAccessManagement.Application.Contracts.Admin;
using CentralizedAccessManagement.Web.Areas.Configuration.ViewModels.AppPermissions;
using Microsoft.AspNetCore.Mvc;

namespace CentralizedAccessManagement.Web.Areas.Configuration.Controllers;

[Area("Configuration")]
public sealed class AppPermissionsController : Controller
{
    private readonly ICentralizedAccessManagementApi _api;

    public AppPermissionsController(ICentralizedAccessManagementApi api)
    {
        _api = api;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] string? appKey, CancellationToken cancellationToken)
    {
        var key = appKey?.Trim();
        IReadOnlyList<PermissionResponse> permissions = Array.Empty<PermissionResponse>();
        string? error = null;

        if (!string.IsNullOrWhiteSpace(key))
        {
            try
            {
                permissions = await _api.GetPermissionsForAppAsync(key, cancellationToken);
            }
            catch (Exception ex)
            {
                error = ex.Message;
            }
        }

        return View(
            new AppPermissionsIndexViewModel
            {
                AppKey = key,
                Permissions = permissions,
                Error = error,
            }
        );
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddPermission(
        [FromForm] AddPermissionForm form,
        CancellationToken cancellationToken)
    {
        var appKey = form.AppKey?.Trim();
        if (string.IsNullOrWhiteSpace(appKey))
        {
            TempData["Error"] = "AppKey is required.";
            return RedirectToAction(nameof(Index));
        }

        var name = form.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = "Permission name is required.";
            return RedirectToAction(nameof(Index), new { appKey });
        }

        try
        {
            await _api.SyncPermissionsAsync(
                appKey,
                new PermissionSyncRequest(
                    Audience: string.IsNullOrWhiteSpace(form.Audience) ? null : form.Audience.Trim(),
                    Permissions: new[]
                    {
                        new PermissionDefinition(
                            Name: name,
                            Description: string.IsNullOrWhiteSpace(form.Description) ? null : form.Description.Trim(),
                            Group: string.IsNullOrWhiteSpace(form.Group) ? null : form.Group.Trim()
                        )
                    }
                ),
                cancellationToken
            );

            TempData["Success"] = "Permission synced successfully.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), new { appKey });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BulkSync(
        [FromForm] BulkPermissionSyncForm form,
        CancellationToken cancellationToken)
    {
        var appKey = form.AppKey?.Trim();
        if (string.IsNullOrWhiteSpace(appKey))
        {
            TempData["Error"] = "AppKey is required.";
            return RedirectToAction(nameof(Index));
        }

        var raw = form.PermissionsText ?? string.Empty;
        var names = raw
            .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Trim())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (names.Count == 0)
        {
            TempData["Error"] = "Paste at least one permission name (one per line).";
            return RedirectToAction(nameof(Index), new { appKey });
        }

        try
        {
            await _api.SyncPermissionsAsync(
                appKey,
                new PermissionSyncRequest(
                    Audience: string.IsNullOrWhiteSpace(form.Audience) ? null : form.Audience.Trim(),
                    Permissions: names
                        .Select(n => new PermissionDefinition(Name: n, Description: null, Group: null))
                        .ToList()
                ),
                cancellationToken
            );

            TempData["Success"] = $"Synced {names.Count} permission(s).";
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), new { appKey });
    }
}

