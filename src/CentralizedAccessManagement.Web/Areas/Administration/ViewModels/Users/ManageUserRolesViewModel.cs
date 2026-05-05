namespace CentralizedAccessManagement.Web.Areas.Administration.ViewModels.Users;

public sealed class ManageUserRolesViewModel
{
    public required Guid UserId { get; init; }

    public required string Title { get; init; }

    public required List<UserRoleToggle> UserRoles { get; init; }

    public sealed class UserRoleToggle
    {
        public required string RoleName { get; init; }

        public bool Selected { get; set; }
    }
}

