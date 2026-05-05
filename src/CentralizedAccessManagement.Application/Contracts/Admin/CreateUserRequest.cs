using System.ComponentModel.DataAnnotations;

namespace CentralizedAccessManagement.Application.Contracts.Admin;

public sealed record CreateUserRequest(
    [property: Required] string UserName,
    [property: Required, EmailAddress] string Email,
    [property: Required] string Password
);

