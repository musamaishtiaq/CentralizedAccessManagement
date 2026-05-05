namespace CentralizedAccessManagement.Application.Contracts.Apps;

public sealed record PermissionSyncRequest(
    string? Audience,
    IReadOnlyList<PermissionDefinition> Permissions
);

