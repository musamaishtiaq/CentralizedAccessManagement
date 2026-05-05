using System.ComponentModel.DataAnnotations;

namespace CentralizedAccessManagement.Application.Contracts.Admin;

public sealed record UpdateUserRequest(
    [property: Required] string UserName,
    [property: Required, EmailAddress] string Email
);

