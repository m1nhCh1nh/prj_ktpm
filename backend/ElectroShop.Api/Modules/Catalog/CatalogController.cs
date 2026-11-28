using ElectroShop.Api.Modules.Catalog;
using ElectroShop.Api.Shared.Common;
using ElectroShop.Api.Shared.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace ElectroShop.Api.Controllers;

[ApiController]
[Route("api/categories")]
public sealed class CategoriesController(CategoryTreeService categoryTreeService) : ControllerBase
{
    [HttpGet("tree")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<CategoryTreeDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTree(CancellationToken cancellationToken)
    {
        var categories = await categoryTreeService.GetTreeAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<CategoryTreeDto>>.Ok(categories));
    }
}
