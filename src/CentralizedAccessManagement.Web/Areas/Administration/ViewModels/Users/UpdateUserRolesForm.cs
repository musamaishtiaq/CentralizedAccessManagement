using System.ComponentModel.DataAnnotations;

namespace CentralizedAccessManagement.Web.Areas.Administration.ViewModels.Users;

public sealed class UpdateUserRolesForm
{
    [Required]
    public Guid UserId { get; set; }

    public List<string> Roles { get; set; } = new();
}

