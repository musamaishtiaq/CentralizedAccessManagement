using CentralizedAccessManagement.Application.Contracts.Auth;
using CentralizedAccessManagement.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CentralizedAccessManagement.IdentityApi.Controllers.v1;

[ApiController]
[Route("api/v1/[controller]")]
public sealed class TokenController : ControllerBase
{
    private readonly ITokenService _tokenService;

    public TokenController(ITokenService tokenService)
    {
        _tokenService = tokenService;
    }

    [HttpPost("login")]
    public async Task<ActionResult<TokenResponse>> LoginAsync(
        [FromBody] TokenRequest request,
        CancellationToken cancellationToken
    )
    {
        try
        {
            var response = await _tokenService.LoginAsync(request, cancellationToken);
            return Ok(response);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("refresh-token")]
    public async Task<ActionResult<TokenResponse>> RefreshTokenAsync(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken
    )
    {
        try
        {
            var response = await _tokenService.RefreshAsync(request, cancellationToken);
            return Ok(response);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}

