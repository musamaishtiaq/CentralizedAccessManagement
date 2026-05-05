namespace CentralizedAccessManagement.Web.Areas.Configuration.ViewModels.AppPermissions;

public sealed class BulkPermissionSyncForm
{
    public string? AppKey { get; init; }

    public string? Audience { get; init; }

    public string? PermissionsText { get; init; }
}

