namespace CentralizedAccessManagement.Web.Areas.Configuration.ViewModels.AppPermissions;

public sealed class AddPermissionForm
{
    public string? AppKey { get; init; }

    public string? Audience { get; init; }

    public string? Name { get; init; }

    public string? Group { get; init; }

    public string? Description { get; init; }
}

