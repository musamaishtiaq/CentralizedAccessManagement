namespace CentralizedAccessManagement.Application.Contracts.Admin;

public sealed record UpdateRolePermissionsRequest(
    string AppKey,
    IReadOnlyList<string> Permissions
);

