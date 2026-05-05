namespace CentralizedAccessManagement.Application.Contracts.Admin;

public sealed record PermissionResponse(
    string Name,
    string? Description,
    string? Group
);

