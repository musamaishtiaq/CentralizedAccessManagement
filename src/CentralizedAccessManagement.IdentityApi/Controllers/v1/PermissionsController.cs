using CentralizedAccessManagement.Application.Contracts.Admin;
using CentralizedAccessManagement.Infrastructure.Persistence;
using CentralizedAccessManagement.Application.Constants;
using CentralizedAccessManagement.IdentityApi.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CentralizedAccessManagement.IdentityApi.Controllers.v1;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class PermissionsController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public PermissionsController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet("{appKey}/all")]
    [ShouldHavePermission(CamPermissions.CamAction.Permissions, CamPermissions.CamFeature.Roles)]
    public async Task<ActionResult<IReadOnlyList<PermissionResponse>>> GetAllForAppAsync(
        [FromRoute] string appKey,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(appKey))
        {
            return BadRequest(new { message = "appKey is required." });
        }

        var app = await _db.Applications.AsNoTracking()
            .FirstOrDefaultAsync(a => a.AppKey == appKey && a.IsActive, cancellationToken);

        if (app is null)
        {
            return NotFound(new { message = $"Unknown or inactive app '{appKey}'." });
        }

        var permissions = await _db.Permissions.AsNoTracking()
            .Where(p => p.AppId == app.Id)
            .OrderBy(p => p.Group)
            .ThenBy(p => p.Name)
            .Select(p => new PermissionResponse(p.Name, p.Description, p.Group))
            .ToListAsync(cancellationToken);

        return Ok(permissions);
    }
}

