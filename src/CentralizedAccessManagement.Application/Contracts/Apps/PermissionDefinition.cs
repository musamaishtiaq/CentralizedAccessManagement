namespace CentralizedAccessManagement.Application.Contracts.Apps;

public sealed record PermissionDefinition(
    string Name,
    string? Description,
    string? Group
);

