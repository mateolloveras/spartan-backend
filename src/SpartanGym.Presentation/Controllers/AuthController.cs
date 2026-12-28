using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpartanGym.Application.Features.Auth.Queries.WhoAmI;

namespace SpartanGym.Presentation.Controllers;

[ApiController]
[Authorize]
[Route("auth")]
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;

    public AuthController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("whoami")]
    [ProducesResponseType(typeof(WhoAmIResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> WhoAmI(CancellationToken cancellationToken)
    {
        var tokenRoles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
        var result = await _mediator.Send(new WhoAmIQuery(tokenRoles), cancellationToken);
        return Ok(result);
    }
}
