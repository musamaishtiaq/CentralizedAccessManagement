namespace CentralizedAccessManagement.Application.Contracts.Admin;

public sealed record RoleResponse(
    Guid Id,
    string? Name
);

