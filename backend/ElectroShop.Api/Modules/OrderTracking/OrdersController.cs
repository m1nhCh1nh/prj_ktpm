using System.Security.Claims;
using ElectroShop.Api.Shared.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ElectroShop.Api.Modules.OrderTracking;

[ApiController]
[Authorize]
[Route("api/orders")]
public sealed class OrdersController(OrderQueries queries, OrderLifecycleService lifecycle) : ControllerBase
{
    private int? CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) && id > 0 ? id : null;

    [HttpGet("my")]
    public async Task<IActionResult> My(CancellationToken ct)
    {
        if (CurrentUserId is not int userId) return Unauthorized();
        return Ok(ApiResponse<IReadOnlyList<OrderSummaryDto>>.Ok(await queries.GetMyOrdersAsync(userId, ct)));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Detail(int id, CancellationToken ct)
    {
        if (CurrentUserId is not int userId) return Unauthorized();
        var order = await queries.GetDetailAsync(id, userId, ct);
        if (order is null) return Problem(statusCode: 404, title: "Không tìm thấy đơn hàng.");
        return Ok(ApiResponse<OrderDetailDto>.Ok(order));
    }

    [HttpPatch("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        if (CurrentUserId is not int userId) return Unauthorized();
        try
        {
            if (!await lifecycle.CancelForCustomerAsync(id, userId, ct))
                return Problem(statusCode: 404, title: "Không tìm thấy đơn hàng.");
            return Ok(ApiResponse<bool>.Ok(true, "Đã hủy đơn hàng."));
        }
        catch (OrderRuleException ex)
        {
            return Problem(statusCode: 400, title: ex.Message);
        }
    }

    [HttpGet("notifications")]
    public async Task<IActionResult> Notifications(CancellationToken ct)
    {
        if (CurrentUserId is not int userId) return Unauthorized();
        return Ok(ApiResponse<IReadOnlyList<OrderNotificationDto>>.Ok(await queries.GetNotificationsAsync(userId, ct)));
    }
}
