namespace CentralizedAccessManagement.Application.Contracts.Admin;

public sealed record UpdateUserRolesRequest(IReadOnlyList<string> Roles);

