using Application.Products;
using Application.Products.Commands;
using Application.Products.Queries;
using Domain;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace RestWebApi.Controllers;

[ApiController]
[Route("api/[controller]/v1")]
[Authorize(Roles = Roles.Admin)]
public class ProductsController(ISender sender) : ControllerBase
{
    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> GetProducts([FromQuery] string? name, CancellationToken ct)
        => Ok(await sender.Send(new SearchProductsQuery(name), ct));

    [AllowAnonymous, HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
        => Ok(await sender.Send(new GetProductByIdQuery(id), ct));

    [HttpPost]
    public async Task<IActionResult> AddProduct([FromBody] ProductInput input, CancellationToken ct)
    {
        int id = await sender.Send(new CreateProductCommand(input), ct);
        return CreatedAtAction(nameof(GetById), new { id }, new { id });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateProduct(int id, [FromBody] ProductInput input, CancellationToken ct)
    {
        await sender.Send(new UpdateProductCommand(id, input), ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteProduct(int id, CancellationToken ct)
    {
        await sender.Send(new DeleteProductCommand(id), ct);
        return NoContent();
    }
}
