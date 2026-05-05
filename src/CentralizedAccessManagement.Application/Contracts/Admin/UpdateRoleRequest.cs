using System.ComponentModel.DataAnnotations;

namespace CentralizedAccessManagement.Application.Contracts.Admin;

public sealed record UpdateRoleRequest([property: Required] string Name);

