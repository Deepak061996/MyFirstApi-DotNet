# MyFirstApi (.NET Web API)

User Authentication & Management API built with **.NET**, **Dapper**, **MySQL**, **JWT**, **BCrypt**, **MailKit**, and **Fast2SMS**.

## Setup & Run
1. Import `Database/schema.sql` into MySQL (`my_api_db`).
2. Copy `appsettings.example.json` to `appsettings.json` and fill in your DB, JWT, Gmail SMTP, and Fast2SMS credentials.
3. Run:
   ```bash
   dotnet run
