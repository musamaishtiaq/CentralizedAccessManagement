using System.ComponentModel.DataAnnotations;

namespace CentralizedAccessManagement.Web.Areas.Identity.ViewModels.Auth;

public sealed class LoginViewModel
{
    [Required]
    public string UserName { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string AppKey { get; set; } = "CAM";
}

