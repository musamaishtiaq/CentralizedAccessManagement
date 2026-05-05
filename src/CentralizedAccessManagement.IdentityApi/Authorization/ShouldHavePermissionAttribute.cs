using CentralizedAccessManagement.Application.Constants;
using Microsoft.AspNetCore.Authorization;

namespace CentralizedAccessManagement.IdentityApi.Authorization;

public sealed class ShouldHavePermissionAttribute : AuthorizeAttribute
{
    public ShouldHavePermissionAttribute(string action, string feature)
    {
        Policy = CamPermissions.NameFor(action, feature);
    }
}

