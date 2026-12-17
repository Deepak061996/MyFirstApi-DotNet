namespace MyFirstApi.Models.DTOs;

public record RegisterRequestDto(string FullName, string EmailOrPhone, string Password);
public record OtpVerifyRequestDto(string EmailOrPhone, string Otp);
public record LoginRequestDto(string EmailOrPhone, string Password);

public record SendOtpRequestDto(string EmailOrPhone);

public record VerifyResetOtpDto(string EmailOrPhone, string Otp);

public record ResetPasswordRequestDto(string EmailOrPhone, string NewPassword);

public record AuthResponseDto(
    string Token,
    int Id,
    string FullName,
    string Email,
    string? Phone
);