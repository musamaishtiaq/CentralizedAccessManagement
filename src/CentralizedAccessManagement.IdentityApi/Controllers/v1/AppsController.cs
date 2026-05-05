using CentralizedAccessManagement.Application.Contracts.Apps;
using CentralizedAccessManagement.Domain.Entities;
using CentralizedAccessManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CentralizedAccessManagement.IdentityApi.Controllers.v1;

[ApiController]
[Route("api/v1/[controller]")]
public sealed class AppsController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public AppsController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpPost("{appKey}/permissions:sync")]
    public async Task<IActionResult> SyncPermissionsAsync(
        [FromRoute] string appKey,
        [FromBody] PermissionSyncRequest request,
        CancellationToken cancellationToken
    )
    {
        if (string.IsNullOrWhiteSpace(appKey))
        {
            return BadRequest(new { message = "appKey is required." });
        }

        var permissions = request.Permissions ?? Array.Empty<PermissionDefinition>();
        if (permissions.Count == 0)
        {
            return BadRequest(new { message = "At least one permission is required." });
        }

        var app = await _db.Applications.FirstOrDefaultAsync(x => x.AppKey == appKey, cancellationToken);
        if (app is null)
        {
            if (string.IsNullOrWhiteSpace(request.Audience))
            {
                return BadRequest(new { message = "Audience is required when registering a new app." });
            }

            app = new ApplicationEntity
            {
                AppKey = appKey,
                Audience = request.Audience,
                IsActive = true,
            };

            await _db.Applications.AddAsync(app, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);
        }

        var incomingNames = permissions
            .Select(p => p.Name?.Trim())
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (incomingNames.Count == 0)
        {
            return BadRequest(new { message = "Permissions contain no valid names." });
        }

        var existing = await _db.Permissions
            .Where(p => p.AppId == app.Id && incomingNames.Contains(p.Name))
            .ToListAsync(cancellationToken);

        var existingByName = existing.ToDictionary(x => x.Name, StringComparer.Ordinal);

        var created = 0;
        var updated = 0;

        foreach (var p in permissions)
        {
            var name = p.Name?.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            if (!existingByName.TryGetValue(name, out var row))
            {
                await _db.Permissions.AddAsync(
                    new PermissionEntity
                    {
                        AppId = app.Id,
                        Name = name,
                        Description = p.Description,
                        Group = p.Group,
                    },
                    cancellationToken
                );
                created++;
                continue;
            }

            // Update metadata if changed (Name is immutable).
            var changed = false;
            if (row.Description != p.Description)
            {
                row.Description = p.Description;
                changed = true;
            }

            if (row.Group != p.Group)
            {
                row.Group = p.Group;
                changed = true;
            }

            if (changed)
            {
                updated++;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        return Ok(
            new
            {
                appKey = app.AppKey,
                audience = app.Audience,
                created,
                updated,
                totalReceived = permissions.Count,
                uniqueNames = incomingNames.Count,
            }
        );
    }
}

