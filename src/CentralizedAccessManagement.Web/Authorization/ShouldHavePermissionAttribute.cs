using CentralizedAccessManagement.Application.Constants;
using Microsoft.AspNetCore.Authorization;

namespace CentralizedAccessManagement.Web.Authorization;

public sealed class ShouldHavePermissionAttribute : AuthorizeAttribute
{
    public ShouldHavePermissionAttribute(string action, string feature)
    {
        Policy = CamPermissions.NameFor(action, feature);
    }
}

