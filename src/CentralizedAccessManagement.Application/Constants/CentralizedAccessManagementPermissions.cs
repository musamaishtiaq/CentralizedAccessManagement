namespace CentralizedAccessManagement.Application.Constants;

public static class CentralizedAccessManagementPermissions
{
    public sealed record Permission(string Name, string? Description, string? Group);

    public static class Administration
    {
        private const string Group = "Administration";

        public static class Users
        {
            private const string Prefix = "Administration.Users";

            public static readonly Permission View = new($"{Prefix}.View", "View users", Group);
            public static readonly Permission Create = new($"{Prefix}.Create", "Create users", Group);
            public static readonly Permission Edit = new($"{Prefix}.Edit", "Edit users", Group);
            public static readonly Permission Delete = new($"{Prefix}.Delete", "Delete users", Group);
            public static readonly Permission UserRoles = new($"{Prefix}.UserRoles", "Manage user roles", Group);
        }

        public static class Roles
        {
            private const string Prefix = "Administration.Roles";

            public static readonly Permission View = new($"{Prefix}.View", "View roles", Group);
            public static readonly Permission Create = new($"{Prefix}.Create", "Create roles", Group);
            public static readonly Permission Edit = new($"{Prefix}.Edit", "Edit roles", Group);
            public static readonly Permission Delete = new($"{Prefix}.Delete", "Delete roles", Group);
            public static readonly Permission RolePermissions = new($"{Prefix}.RolePermissions", "Manage role permissions", Group);
        }
    }

    public static IReadOnlyList<Permission> All { get; } =
    [
        Administration.Users.View,
        Administration.Users.Create,
        Administration.Users.Edit,
        Administration.Users.Delete,
        Administration.Users.UserRoles,

        Administration.Roles.View,
        Administration.Roles.Create,
        Administration.Roles.Edit,
        Administration.Roles.Delete,
        Administration.Roles.RolePermissions,
    ];
}

