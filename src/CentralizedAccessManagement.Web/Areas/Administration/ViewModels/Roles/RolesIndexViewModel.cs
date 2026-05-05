using CentralizedAccessManagement.Application.Contracts.Admin;

namespace CentralizedAccessManagement.Web.Areas.Administration.ViewModels.Roles;

public sealed class RolesIndexViewModel
{
    public required string AppKey { get; init; }

    public required IReadOnlyList<RoleResponse> Roles { get; init; }

    public Guid? SelectedRoleId { get; init; }

    public string? SelectedRoleName { get; init; }

    public required IReadOnlyList<PermissionResponse> AllPermissions { get; init; }

    public required IReadOnlyCollection<string> SelectedPermissions { get; init; }
}

