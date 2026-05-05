namespace CentralizedAccessManagement.Application.Constants;

public static class CamPermissions
{
    public sealed record Permission(string Name, string? Description, string? Group);

    public static class CamAction
    {
        public const string View = "View";
        public const string Create = "Create";
        public const string Edit = "Edit";
        public const string Delete = "Delete";
        public const string Roles = "Roles";
        public const string Permissions = "Permissions";
    }

    public static class CamFeature
    {
        public const string Users = "Users";
        public const string Roles = "Roles";
    }

    public static string NameFor(string action, string feature) => $"Perm.{feature}.{action}";

    public static class Administration
    {
        private const string Group = "Administration";

        public static class Users
        {
            public static readonly Permission View =
                new(NameFor(CamAction.View, CamFeature.Users), "View users", Group);

            public static readonly Permission Create =
                new(NameFor(CamAction.Create, CamFeature.Users), "Create users", Group);

            public static readonly Permission Edit =
                new(NameFor(CamAction.Edit, CamFeature.Users), "Edit users", Group);

            public static readonly Permission Delete =
                new(NameFor(CamAction.Delete, CamFeature.Users), "Delete users", Group);

            public static readonly Permission Roles =
                new(NameFor(CamAction.Roles, CamFeature.Users), "Manage user roles", Group);
        }

        public static class Roles
        {
            public static readonly Permission View =
                new(NameFor(CamAction.View, CamFeature.Roles), "View roles", Group);

            public static readonly Permission Create =
                new(NameFor(CamAction.Create, CamFeature.Roles), "Create roles", Group);

            public static readonly Permission Edit =
                new(NameFor(CamAction.Edit, CamFeature.Roles), "Edit roles", Group);

            public static readonly Permission Delete =
                new(NameFor(CamAction.Delete, CamFeature.Roles), "Delete roles", Group);

            public static readonly Permission Permissions =
                new(NameFor(CamAction.Permissions, CamFeature.Roles), "Manage role permissions", Group);
        }
    }

    public static IReadOnlyList<Permission> Admin { get; } =
    [
        Administration.Users.View,
        Administration.Users.Create,
        Administration.Users.Edit,
        Administration.Users.Delete,
        Administration.Users.Roles,

        Administration.Roles.View,
        Administration.Roles.Create,
        Administration.Roles.Edit,
        Administration.Roles.Delete,
        Administration.Roles.Permissions,
    ];
}

