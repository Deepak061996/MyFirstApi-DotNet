using System.Text;
using System.Text.Json;

namespace MyFirstApi.Services;

public class SmsService : ISmsService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _config;

    public SmsService(HttpClient httpClient, IConfiguration config)
    {
        _httpClient = httpClient;
        _config = config;
    }

    public async Task SendOtpSmsAsync(string phoneNumber, string otp)
    {
        var apiKey = _config["SmsSettings:ApiKey"]
            ?? throw new InvalidOperationException("SmsSettings:ApiKey is missing.");

        // +91 ya spaces hata kar clean 10-digit number rakhein
        var cleanPhone = phoneNumber.Replace("+91", "").Replace(" ", "").Trim();

        var request = new HttpRequestMessage(HttpMethod.Post, "https://www.fast2sms.com/dev/bulkV2");
        request.Headers.TryAddWithoutValidation("authorization", apiKey);

        var payload = new
        {
            route = "q",
            message = $"Your OTP verification code is {otp}. Valid for 5 minutes.",
            numbers = cleanPhone
        };

        request.Content = new StringContent(
            JsonSerializer.Serialize(payload),
            Encoding.UTF8,
            "application/json"
        );

        var response = await _httpClient.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync();
            throw new Exception($"SMS failed ({response.StatusCode}): {errorBody}");
        }
    }
}