using Application.Orders;
using Application.Orders.Commands;
using Application.Orders.Queries;
using Domain;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace RestWebApi.Controllers;

[ApiController]
[Authorize(Roles = Roles.Customer + "," + Roles.Admin)]
[Route("api/[controller]/v1")]
public class OrdersController(ISender sender) : ControllerBase
{
    private string? OwnerId => User.IsInRole(Roles.Admin) ? null : User.FindFirstValue("sub")!;

    [HttpPost]
    [HttpPost("/porudzbine")]
    public async Task<IActionResult> Create([FromBody] OrderInput input, CancellationToken ct)
    {
        var command = new CreateOrderCommand(User.FindFirstValue("sub")!, User.FindFirstValue("email")!, input.Items);
        var order = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
    }

    [HttpGet]
    public async Task<IActionResult> GetOrders(CancellationToken ct)
        => Ok(await sender.Send(new GetOrdersQuery(OwnerId), ct));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        var result = await sender.Send(new GetOrdersQuery(OwnerId, id), ct);
        return result.Count == 0 ? NotFound() : Ok(result[0]);
    }
}
