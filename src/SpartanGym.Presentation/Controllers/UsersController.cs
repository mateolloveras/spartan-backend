using System.Text.Json.Serialization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpartanGym.Application.Features.Users;
using SpartanGym.Application.Features.Users.Commands.SyncMyUser;
using SpartanGym.Application.Features.Users.Commands.UpdateMyProfile;
using SpartanGym.Application.Features.Users.Queries.GetMyProfile;

namespace SpartanGym.Presentation.Controllers;

[ApiController]
[Authorize]
[Route("users")]
public class UsersController : ControllerBase
{
    private readonly IMediator _mediator;

    public UsersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("me/sync")]
    [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SyncMe(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new SyncMyUserCommand(), cancellationToken);
        return Ok(result);
    }

    [HttpGet("me")]
    [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetMyProfileQuery(), cancellationToken);
        return Ok(result);
    }

    [HttpPut("me")]
    [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> UpdateMe(
        [FromBody] UpdateMyProfileRequest request, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new UpdateMyProfileCommand(request.Dni, request.Phone), cancellationToken);
        return Ok(result);
    }

    public record UpdateMyProfileRequest(
        [property: JsonPropertyName("dni")] string? Dni,
        [property: JsonPropertyName("phone")] string? Phone);
}
