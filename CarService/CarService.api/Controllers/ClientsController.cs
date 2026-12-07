// ClientsController.cs
using CarService.Api.Auth;
using CarService.BLL.Common;
using CarService.BLL.Dtos;
using CarService.BLL.Features.Clients;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarService.Api.Controllers;

[ApiController]
[Route("api/clients")]
[Authorize(Policy = Policies.StaffOnly)]
public class ClientsController : ControllerBase
{
    private readonly IMediator _mediator;
    public ClientsController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<ClientListItemDto>>> GetAll(
        [FromQuery] PageQuery query, CancellationToken ct) =>
        await _mediator.Send(new GetClientsQuery(query), ct);
}