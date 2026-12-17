namespace MyFirstApi.Models.Entities;

public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsVerify { get; set; }
    public string? OtpCode { get; set; }
    public DateTime? OtpExpiryTime { get; set; }
    public string SecurityStamp { get; set; } = string.Empty;
}