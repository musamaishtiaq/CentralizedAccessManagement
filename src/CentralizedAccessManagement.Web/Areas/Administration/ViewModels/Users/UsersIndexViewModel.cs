using CentralizedAccessManagement.Application.Contracts.Admin;

namespace CentralizedAccessManagement.Web.Areas.Administration.ViewModels.Users;

public sealed class UsersIndexViewModel
{
    public required IReadOnlyList<UserResponse> Users { get; init; }

    public required IReadOnlyList<RoleResponse> Roles { get; init; }

    public required IReadOnlyDictionary<Guid, IReadOnlyCollection<string>> UserRolesByUserId { get; init; }
}

