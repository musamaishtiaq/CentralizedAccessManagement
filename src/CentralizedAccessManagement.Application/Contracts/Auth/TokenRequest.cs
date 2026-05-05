namespace CentralizedAccessManagement.Application.Contracts.Auth;

public sealed record TokenRequest(
    string UserName,
    string Password,
    string? AppKey = null,
    string? ClientId = null
);

