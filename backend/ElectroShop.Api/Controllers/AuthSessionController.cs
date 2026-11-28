using System.Security.Claims;
using ElectroShop.Api.Shared.Common;
using ElectroShop.Api.Shared.Contracts;
using ElectroShop.Api.Shared.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ElectroShop.Api.Controllers;

[ApiController, Route("api/auth"), Authorize]
public sealed class AuthSessionController(AppDbContext db) : ControllerBase
{
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await db.Users.AsNoTracking().SingleAsync(u => u.Id == id, ct);
        return Ok(ApiResponse<UserDto>.Ok(new(user.Id, user.FullName, user.Email, user.Role)));
    }
}
