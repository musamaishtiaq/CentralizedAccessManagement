using System.ComponentModel.DataAnnotations;

namespace CentralizedAccessManagement.Application.Contracts.Admin;

public sealed record CreateRoleRequest([property: Required] string Name);

