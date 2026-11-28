using ElectroShop.Api.Shared.Common;
using ElectroShop.Api.Shared.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace ElectroShop.Api.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsController(IProductQueryService productQueryService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<ProductDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] int? categoryId,
        [FromQuery] string? q,
        CancellationToken cancellationToken)
    {
        var products = await productQueryService.SearchAsync(categoryId, q, cancellationToken);
        return Ok(ApiResponse<List<ProductDto>>.Ok(products));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<ProductDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var product = await productQueryService.GetByIdAsync(id, cancellationToken);
        return product is null
            ? NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "Không tìm thấy sản phẩm." })
            : Ok(ApiResponse<ProductDto>.Ok(product));
    }
}
