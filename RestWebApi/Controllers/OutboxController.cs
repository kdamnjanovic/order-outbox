using Application.Outbox.Queries;
using Domain;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace RestWebApi.Controllers;

[ApiController]
[Route("api/[controller]/v1")]
[Authorize(Roles = Roles.Admin)]
public class OutboxController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetMessages([FromQuery] int? orderId, CancellationToken ct)
        => Ok(await sender.Send(new GetOutboxQuery(orderId), ct));
}
