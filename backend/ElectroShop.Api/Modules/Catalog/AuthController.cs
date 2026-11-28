using System.ComponentModel.DataAnnotations;
using ElectroShop.Api.Shared.Common;
using ElectroShop.Api.Shared.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace ElectroShop.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length > 120)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Họ tên không hợp lệ."
            });
        }

        if (!new EmailAddressAttribute().IsValid(request.Email) ||
            request.Password.Length < 8 ||
            request.Password.Length > 128)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Email hoặc mật khẩu không hợp lệ (mật khẩu cần ít nhất 8 ký tự)."
            });
        }

        var result = await authService.RegisterAsync(request, cancellationToken);
        return result is null
            ? Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Email này đã được đăng ký."
            })
            : StatusCode(StatusCodes.Status201Created, ApiResponse<AuthResponse>.Ok(result));
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        if (!new EmailAddressAttribute().IsValid(request.Email) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Email hoặc mật khẩu không hợp lệ."
            });
        }

        var result = await authService.LoginAsync(request, cancellationToken);
        return result is null
            ? Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Email hoặc mật khẩu không chính xác."
            })
            : Ok(ApiResponse<AuthResponse>.Ok(result));
    }
}
