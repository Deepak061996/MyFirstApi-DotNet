using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace MyFirstApi.Services;

public class EmailService : IEmailService
{
    private readonly IConfiguration _config;

    public EmailService(IConfiguration config)
    {
        _config = config;
    }

    public async Task SendOtpEmailAsync(string toEmail, string otp)
    {
        var settings = _config.GetSection("EmailSettings");

        var host = settings["Host"] ?? throw new InvalidOperationException("EmailSettings:Host is missing.");
        var portStr = settings["Port"] ?? throw new InvalidOperationException("EmailSettings:Port is missing.");
        var senderEmail = settings["SenderEmail"] ?? throw new InvalidOperationException("EmailSettings:SenderEmail is missing.");
        var senderName = settings["SenderName"] ?? "MyFirstApi";
        var password = settings["Password"] ?? throw new InvalidOperationException("EmailSettings:Password is missing.");

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(senderName, senderEmail));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = "Your OTP Verification Code";

        message.Body = new TextPart("html")
        {
            Text = $@"
                <div style='font-family: Arial, sans-serif; padding: 16px;'>
                    <h2>Verification Code</h2>
                    <p>Your OTP is:</p>
                    <h1 style='letter-spacing: 4px; color: #4f46e5;'>{otp}</h1>
                    <p>This OTP is valid for <b>5 minutes</b>. Do not share it with anyone.</p>
                </div>"
        };

        using var client = new SmtpClient();
        await client.ConnectAsync(host, int.Parse(portStr), SecureSocketOptions.StartTls);
        await client.AuthenticateAsync(senderEmail, password);
        await client.SendAsync(message);
        await client.DisconnectAsync(true);
    }
}