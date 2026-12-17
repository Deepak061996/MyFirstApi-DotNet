using System.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Dapper;
using Microsoft.IdentityModel.Tokens;
using MyFirstApi.Data;
using MyFirstApi.Models.Common;
using MyFirstApi.Models.DTOs;
using MyFirstApi.Models.Entities;

namespace MyFirstApi.Services;

public class AuthService : IAuthService
{
    private readonly IDbConnectionFactory _dbFactory;
    private readonly IConfiguration _config;
    private readonly IEmailService _emailService;
    private readonly ISmsService _smsService;

    public AuthService(
        IDbConnectionFactory dbFactory,
        IConfiguration config,
        IEmailService emailService,
        ISmsService smsService)
    {
        _dbFactory = dbFactory;
        _config = config;
        _emailService = emailService;
        _smsService = smsService;
    }

    // 1. REGISTER FLOW
    public async Task<ApiResponse<string>> RegisterAsync(RegisterRequestDto request)
    {
        using var db = _dbFactory.CreateConnection();
        string input = request.EmailOrPhone.Trim();
        bool isEmail = input.Contains("@");

        var existingUser = await db.QueryFirstOrDefaultAsync<User>(
            "sp_GetUserByEmailOrPhone",
            new { p_EmailOrPhone = input },
            commandType: CommandType.StoredProcedure
        );

        string passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);
        string otp = Random.Shared.Next(100000, 999999).ToString();
        DateTime expiry = DateTime.UtcNow.AddMinutes(5);

        if (existingUser != null)
        {
            if (existingUser.IsVerify)
                return ApiResponse<string>.ErrorResponse("Account already exists. Please login.", 400);

            await db.ExecuteAsync(
                "sp_UpdateUnverifiedUserOtp",
                new
                {
                    p_Id = existingUser.Id,
                    p_FullName = request.FullName,
                    p_PasswordHash = passwordHash,
                    p_OtpCode = otp,
                    p_OtpExpiryTime = expiry
                },
                commandType: CommandType.StoredProcedure
            );
        }
        else
        {
            await db.ExecuteScalarAsync<int>(
                "sp_RegisterUser",
                new
                {
                    p_FullName = request.FullName,
                    p_Email = isEmail ? input : string.Empty,
                    p_Phone = isEmail ? null : input,
                    p_PasswordHash = passwordHash,
                    p_OtpCode = otp,
                    p_OtpExpiryTime = expiry
                },
                commandType: CommandType.StoredProcedure
            );
        }

        // Email / SMS OTP Send
        if (isEmail)
        {
            try
            {
                await _emailService.SendOtpEmailAsync(input, otp);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[EMAIL ERROR]: {ex.Message}");
                return ApiResponse<string>.ErrorResponse($"Failed to send OTP email: {ex.Message}", 500);
            }
        }
        else
        {
            try
            {
                await _smsService.SendOtpSmsAsync(input, otp);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SMS ERROR]: {ex.Message}");
                return ApiResponse<string>.SuccessResponse(
                    otp,
                    $"OTP generated (SMS gateway error: {ex.Message})",
                    200
                );
            }
        }

        return ApiResponse<string>.SuccessResponse(null!, "OTP sent successfully. Please verify your account.", 200);
    }

    // 2. OTP VERIFY FLOW
    public async Task<ApiResponse<AuthResponseDto>> VerifyOtpAsync(OtpVerifyRequestDto request)
    {
        using var db = _dbFactory.CreateConnection();
        var user = await db.QueryFirstOrDefaultAsync<User>(
            "sp_GetUserByEmailOrPhone",
            new { p_EmailOrPhone = request.EmailOrPhone.Trim() },
            commandType: CommandType.StoredProcedure
        );

        if (user == null)
            return ApiResponse<AuthResponseDto>.ErrorResponse("User not found.", 404);

        if (user.OtpCode != request.Otp)
            return ApiResponse<AuthResponseDto>.ErrorResponse("Invalid OTP.", 400);

        if (user.OtpExpiryTime == null || user.OtpExpiryTime < DateTime.UtcNow)
            return ApiResponse<AuthResponseDto>.ErrorResponse("OTP has expired. Please register again.", 400);

        string newStamp = Guid.NewGuid().ToString();
        await db.ExecuteAsync(
            "sp_VerifyUserOtp",
            new { p_Id = user.Id, p_SecurityStamp = newStamp },
            commandType: CommandType.StoredProcedure
        );

        user.SecurityStamp = newStamp;
        string token = GenerateJwtToken(user);

        var responseData = new AuthResponseDto(token, user.Id, user.FullName, user.Email, user.Phone);
        return ApiResponse<AuthResponseDto>.SuccessResponse(responseData, "Account verified successfully.", 200);
    }

    // 3. LOGIN FLOW
    public async Task<ApiResponse<AuthResponseDto>> LoginAsync(LoginRequestDto request)
    {
        using var db = _dbFactory.CreateConnection();
        var user = await db.QueryFirstOrDefaultAsync<User>(
            "sp_GetUserByEmailOrPhone",
            new { p_EmailOrPhone = request.EmailOrPhone.Trim() },
            commandType: CommandType.StoredProcedure
        );

        if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return ApiResponse<AuthResponseDto>.ErrorResponse("Invalid email/phone or password.", 401);

        if (!user.IsVerify)
            return ApiResponse<AuthResponseDto>.ErrorResponse("Account not verified. Please verify OTP first.", 403);

        string newStamp = Guid.NewGuid().ToString();
        await db.ExecuteAsync(
            "sp_UpdateSecurityStamp",
            new { p_Id = user.Id, p_SecurityStamp = newStamp },
            commandType: CommandType.StoredProcedure
        );

        user.SecurityStamp = newStamp;
        string token = GenerateJwtToken(user);

        var responseData = new AuthResponseDto(token, user.Id, user.FullName, user.Email, user.Phone);
        return ApiResponse<AuthResponseDto>.SuccessResponse(responseData, "Login successful.", 200);
    }

    // 4. GET PROFILE FLOW
    public async Task<ApiResponse<AuthResponseDto>> GetProfileAsync(int userId, string? token)
    {
        using var db = _dbFactory.CreateConnection();
        var user = await db.QueryFirstOrDefaultAsync<User>(
            "sp_GetUserById",
            new { p_Id = userId },
            commandType: CommandType.StoredProcedure
        );

        if (user == null)
            return ApiResponse<AuthResponseDto>.ErrorResponse("User not found.", 404);

        var responseData = new AuthResponseDto(token ?? string.Empty, user.Id, user.FullName, user.Email, user.Phone);
        return ApiResponse<AuthResponseDto>.SuccessResponse(responseData, "Profile fetched successfully.", 200);
    }

    // 5. SEND OTP FLOW (Forgot Password / Resend)
    public async Task<ApiResponse<string>> SendOtpAsync(SendOtpRequestDto request)
    {
        string input = request.EmailOrPhone.Trim();
        bool isEmail = input.Contains("@");

        using var db = _dbFactory.CreateConnection();
        var user = await db.QueryFirstOrDefaultAsync<User>(
            "sp_GetUserByEmailOrPhone",
            new { p_EmailOrPhone = input },
            commandType: CommandType.StoredProcedure
        );

        if (user == null)
            return ApiResponse<string>.ErrorResponse("User not found.", 404);

        string otp = Random.Shared.Next(100000, 999999).ToString();
        DateTime expiry = DateTime.UtcNow.AddMinutes(5);

        await db.ExecuteAsync(
            "sp_UpdateVerifiedUserOtp",
            new
            {
                p_Id = user.Id,
                p_OtpCode = otp,
                p_OtpExpiryTime = expiry
            },
            commandType: CommandType.StoredProcedure
        );

        // Email / SMS OTP Send
        if (isEmail)
        {
            try
            {
                await _emailService.SendOtpEmailAsync(input, otp);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[EMAIL ERROR]: {ex.Message}");
                return ApiResponse<string>.ErrorResponse($"Failed to send OTP email: {ex.Message}", 500);
            }
        }
        else
        {
            try
            {
                await _smsService.SendOtpSmsAsync(input, otp);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SMS ERROR]: {ex.Message}");
                return ApiResponse<string>.SuccessResponse(
                    otp,
                    $"OTP generated (SMS gateway error: {ex.Message})",
                    200
                );
            }
        }

        return ApiResponse<string>.SuccessResponse(null!, "OTP sent successfully.", 200);
    }

    // 6. GENERATE JWT TOKEN
    private string GenerateJwtToken(User user)
    {
        var jwtSettings = _config.GetSection("JwtSettings");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim("SecurityStamp", user.SecurityStamp)
        };

        var token = new JwtSecurityToken(
            issuer: jwtSettings["Issuer"],
            audience: jwtSettings["Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddDays(7),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    // 7. VERIFY RESET OTP FLOW
    public async Task<ApiResponse<string>> VerifyResetOtpAsync(VerifyResetOtpDto resetOtpDto)
    {
        using var db = _dbFactory.CreateConnection();
        var user = await db.QueryFirstOrDefaultAsync<User>(
            "sp_GetUserByEmailOrPhone",
            new { p_EmailOrPhone = resetOtpDto.EmailOrPhone.Trim() },
            commandType: CommandType.StoredProcedure
        );

        if (user == null)
            return ApiResponse<string>.ErrorResponse("User not found.", 404);

        if (user.OtpCode != resetOtpDto.Otp)
            return ApiResponse<string>.ErrorResponse("Invalid OTP.", 400);

        if (user.OtpExpiryTime == null || user.OtpExpiryTime < DateTime.UtcNow)
            return ApiResponse<string>.ErrorResponse("OTP has expired. Please request a new one.", 400);

        await db.ExecuteAsync(
            "sp_VerifyUserResetOtp",
            new { p_Id = user.Id },
            commandType: CommandType.StoredProcedure
        );

        return ApiResponse<string>.SuccessResponse(null!, "OTP verified successfully.", 200);
    }

    // 8. RESET PASSWORD FLOW
    public async Task<ApiResponse<string>> ResetPasswordAsync(ResetPasswordRequestDto request)
    {
        using var db = _dbFactory.CreateConnection();
        var user = await db.QueryFirstOrDefaultAsync<User>(
            "sp_GetUserByEmailOrPhone",
            new { p_EmailOrPhone = request.EmailOrPhone.Trim() },
            commandType: CommandType.StoredProcedure
        );

        if (user == null)
            return ApiResponse<string>.ErrorResponse("User not found.", 404);

        string newPasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        await db.ExecuteAsync(
            "sp_ResetUserPassword",
            new { p_Id = user.Id, p_NewPasswordHash = newPasswordHash },
            commandType: CommandType.StoredProcedure
        );

        return ApiResponse<string>.SuccessResponse(null!, "Password reset successfully.", 200);
    }
}