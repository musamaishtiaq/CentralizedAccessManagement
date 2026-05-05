using CentralizedAccessManagement.Application.Contracts.Admin;
using CentralizedAccessManagement.Application.Constants;
using CentralizedAccessManagement.Infrastructure.Identity;
using CentralizedAccessManagement.IdentityApi.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CentralizedAccessManagement.IdentityApi.Controllers.v1;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class UsersController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;

    public UsersController(UserManager<ApplicationUser> userManager, RoleManager<ApplicationRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    [HttpGet("all")]
    [ShouldHavePermission(CamPermissions.CamAction.View, CamPermissions.CamFeature.Users)]
    public ActionResult<IReadOnlyList<UserResponse>> GetAll()
    {
        var users = _userManager.Users
            .Select(u => new UserResponse(u.Id, u.UserName, u.Email))
            .ToList();

        return Ok(users);
    }

    [HttpPost]
    [ShouldHavePermission(CamPermissions.CamAction.Create, CamPermissions.CamFeature.Users)]
    public async Task<ActionResult<UserResponse>> CreateAsync(
        [FromBody] CreateUserRequest request,
        CancellationToken cancellationToken)
    {
        var userName = request.UserName?.Trim();
        var email = request.Email?.Trim();
        var password = request.Password;

        if (string.IsNullOrWhiteSpace(userName))
        {
            return BadRequest(new { message = "UserName is required." });
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return BadRequest(new { message = "Email is required." });
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            return BadRequest(new { message = "Password is required." });
        }

        var user = new ApplicationUser { UserName = userName, Email = email };

        var result = await _userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            return BadRequest(new { message = errors });
        }

        return Ok(new UserResponse(user.Id, user.UserName, user.Email));
    }

    [HttpPut("{userId:guid}")]
    [ShouldHavePermission(CamPermissions.CamAction.Edit, CamPermissions.CamFeature.Users)]
    public async Task<ActionResult<UserResponse>> UpdateAsync(
        [FromRoute] Guid userId,
        [FromBody] UpdateUserRequest request,
        CancellationToken cancellationToken)
    {
        if (userId == Guid.Empty)
        {
            return BadRequest(new { message = "userId is required." });
        }

        var userName = request.UserName?.Trim();
        var email = request.Email?.Trim();

        if (string.IsNullOrWhiteSpace(userName))
        {
            return BadRequest(new { message = "UserName is required." });
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return BadRequest(new { message = "Email is required." });
        }

        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return NotFound(new { message = "User not found." });
        }

        user.UserName = userName;
        user.Email = email;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            return BadRequest(new { message = errors });
        }

        return Ok(new UserResponse(user.Id, user.UserName, user.Email));
    }

    [HttpDelete("{userId:guid}")]
    [ShouldHavePermission(CamPermissions.CamAction.Delete, CamPermissions.CamFeature.Users)]
    public async Task<IActionResult> DeleteAsync([FromRoute] Guid userId, CancellationToken cancellationToken)
    {
        if (userId == Guid.Empty)
        {
            return BadRequest(new { message = "userId is required." });
        }

        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return NotFound(new { message = "User not found." });
        }

        var result = await _userManager.DeleteAsync(user);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            return BadRequest(new { message = errors });
        }

        return Ok(new { message = "User deleted." });
    }

    [HttpGet("{userId:guid}/roles")]
    [ShouldHavePermission(CamPermissions.CamAction.Roles, CamPermissions.CamFeature.Users)]
    public async Task<ActionResult<IReadOnlyList<string>>> GetUserRolesAsync(
        [FromRoute] Guid userId,
        CancellationToken cancellationToken)
    {
        if (userId == Guid.Empty)
        {
            return BadRequest(new { message = "userId is required." });
        }

        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return NotFound(new { message = "User not found." });
        }

        var roles = await _userManager.GetRolesAsync(user);
        return Ok(roles.OrderBy(x => x, StringComparer.Ordinal).ToList());
    }

    [HttpPut("{userId:guid}/roles")]
    [ShouldHavePermission(CamPermissions.CamAction.Roles, CamPermissions.CamFeature.Users)]
    public async Task<IActionResult> UpdateUserRolesAsync(
        [FromRoute] Guid userId,
        [FromBody] UpdateUserRolesRequest request,
        CancellationToken cancellationToken)
    {
        if (userId == Guid.Empty)
        {
            return BadRequest(new { message = "userId is required." });
        }

        var incoming = (request.Roles ?? Array.Empty<string>())
            .Select(r => r?.Trim())
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r!)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return NotFound(new { message = "User not found." });
        }

        foreach (var roleName in incoming)
        {
            if (!await _roleManager.RoleExistsAsync(roleName))
            {
                return BadRequest(new { message = $"Unknown role '{roleName}'." });
            }
        }

        var current = await _userManager.GetRolesAsync(user);

        var toRemove = current.Except(incoming, StringComparer.Ordinal).ToList();
        if (toRemove.Count > 0)
        {
            var removeResult = await _userManager.RemoveFromRolesAsync(user, toRemove);
            if (!removeResult.Succeeded)
            {
                var errors = string.Join("; ", removeResult.Errors.Select(e => e.Description));
                return BadRequest(new { message = errors });
            }
        }

        var toAdd = incoming.Except(current, StringComparer.Ordinal).ToList();
        if (toAdd.Count > 0)
        {
            var addResult = await _userManager.AddToRolesAsync(user, toAdd);
            if (!addResult.Succeeded)
            {
                var errors = string.Join("; ", addResult.Errors.Select(e => e.Description));
                return BadRequest(new { message = errors });
            }
        }

        return Ok(new { message = "User roles updated." });
    }
}

