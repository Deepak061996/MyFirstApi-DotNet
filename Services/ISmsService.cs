namespace MyFirstApi.Services;

public interface ISmsService
{
    Task SendOtpSmsAsync(string phoneNumber, string otp);
}