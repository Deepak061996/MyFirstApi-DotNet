using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyFirstApi.Extensions;
using MyFirstApi.Models.Common;
using MyFirstApi.Models.DTOs;
using MyFirstApi.Services;

namespace MyFirstApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequestDto request)
    {
        var result = await _authService.RegisterAsync(request);
        return StatusCode(result.StatusCode, result);
    }

    [HttpPost("otpVerify")]
    public async Task<IActionResult> OtpVerify([FromBody] OtpVerifyRequestDto request)
    {
        var result = await _authService.VerifyOtpAsync(request);
        return StatusCode(result.StatusCode, result);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
    {
        var result = await _authService.LoginAsync(request);
        return StatusCode(result.StatusCode, result);
    }

    [HttpPost("sendOtp")]
    public async Task<IActionResult> SendOtp([FromBody] SendOtpRequestDto request)
    {
        var result = await _authService.SendOtpAsync(request);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize]
    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile()
    {
        var userId = User.GetUserId();
        if (userId == null)
            return Unauthorized(ApiResponse<string>.ErrorResponse("Invalid token.", 401));

        var token = Request.GetBearerToken();
        var result = await _authService.GetProfileAsync(userId.Value, token);
        return StatusCode(result.StatusCode, result);
    }

    [HttpPost("verifyResetOtp")]
    public async Task<IActionResult> VerifyResetOtp([FromBody] VerifyResetOtpDto request)
    {
    var result = await _authService.VerifyResetOtpAsync(request);
    return StatusCode(result.StatusCode, result);
    }

    [HttpPost("resetPassword")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequestDto request)
    {
        var result = await _authService.ResetPasswordAsync(request);
        return StatusCode(result.StatusCode, result);
    }

}