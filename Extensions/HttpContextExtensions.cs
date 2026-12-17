using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace MyFirstApi.Extensions;

public static class HttpContextExtensions
{
    // 1. Token se direct UserId (int) nikalne ke liye
    public static int? GetUserId(this ClaimsPrincipal user)
    {
        var userIdStr = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(userIdStr, out int userId) ? userId : null;
    }

    // 2. Authorization Header se direct Bearer Token nikalne ke liye
    public static string GetBearerToken(this HttpRequest request)
    {
        var authHeader = request.Headers.Authorization.ToString();
        return authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? authHeader["Bearer ".Length..].Trim()
            : string.Empty;
    }
}