namespace CentralizedAccessManagement.Application.Contracts.Admin;

public sealed record UserResponse(
    Guid Id,
    string? UserName,
    string? Email
);

