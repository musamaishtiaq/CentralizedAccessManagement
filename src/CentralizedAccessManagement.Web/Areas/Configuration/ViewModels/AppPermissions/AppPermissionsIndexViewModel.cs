using CentralizedAccessManagement.Application.Contracts.Admin;

namespace CentralizedAccessManagement.Web.Areas.Configuration.ViewModels.AppPermissions;

public sealed class AppPermissionsIndexViewModel
{
    public string? AppKey { get; init; }

    public IReadOnlyList<PermissionResponse> Permissions { get; init; } = Array.Empty<PermissionResponse>();

    public string? Error { get; init; }
}

