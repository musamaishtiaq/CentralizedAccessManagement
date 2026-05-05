using System.ComponentModel.DataAnnotations;

namespace CentralizedAccessManagement.Web.Areas.Administration.ViewModels.Roles;

public sealed class UpdateRolePermissionsForm
{
    [Required]
    public Guid RoleId { get; set; }

    [Required]
    public string AppKey { get; set; } = "CAM";

    public List<string> Permissions { get; set; } = new();
}

