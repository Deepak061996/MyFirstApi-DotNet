using System.Data;
using MyFirstApi.Data;
using System.Security.Claims;
using System.Text;
using Dapper;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using MyFirstApi.Models.Entities;
using MyFirstApi.Services;
using MySqlConnector;

var builder = WebApplication.CreateBuilder(args);

// 1. Register AuthService
builder.Services.AddSingleton<IDbConnectionFactory, DbConnectionFactory>();

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddHttpClient<ISmsService, SmsService>();

// 2. JWT Authentication + Single-Device Login Check
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = Encoding.UTF8.GetBytes(jwtSettings["Key"]!);
var connString = builder.Configuration.GetConnectionString("DefaultConnection")!;

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings["Issuer"],
            ValidAudience = jwtSettings["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(secretKey)
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var emailOrPhone = context.Principal?.FindFirst(ClaimTypes.Email)?.Value;
                var tokenStamp = context.Principal?.FindFirst("SecurityStamp")?.Value;

                if (emailOrPhone != null && tokenStamp != null)
                {
                    using var db = new MySqlConnection(connString);
                    var user = await db.QueryFirstOrDefaultAsync<User>(
                        "sp_GetUserByEmailOrPhone",
                        new { p_EmailOrPhone = emailOrPhone },
                        commandType: CommandType.StoredProcedure
                    );

                    if (user == null || user.SecurityStamp != tokenStamp)
                    {
                        context.Fail("Session expired. Logged in from another device.");
                    }
                }
            }
        };
    });

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();