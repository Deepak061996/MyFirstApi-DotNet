using MyFirstApi.Models.Common;
using MyFirstApi.Models.DTOs;

namespace MyFirstApi.Services;

public interface IAuthService
{
    Task<ApiResponse<string>> RegisterAsync(RegisterRequestDto request);
    Task<ApiResponse<AuthResponseDto>> VerifyOtpAsync(OtpVerifyRequestDto request);
    Task<ApiResponse<AuthResponseDto>> LoginAsync(LoginRequestDto request);
    Task<ApiResponse<AuthResponseDto>> GetProfileAsync(int userId, string? token);
    Task<ApiResponse<string>> SendOtpAsync(SendOtpRequestDto request);

    Task<ApiResponse<string>> VerifyResetOtpAsync(VerifyResetOtpDto request);

    Task<ApiResponse<string>> ResetPasswordAsync(ResetPasswordRequestDto request);

}