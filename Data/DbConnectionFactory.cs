using System.Data;
using MySqlConnector;

namespace MyFirstApi.Data;

public interface IDbConnectionFactory
{
    IDbConnection CreateConnection();
}

public class DbConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;

    public DbConnectionFactory(IConfiguration config)
    {
        _connectionString = config.GetConnectionString("DefaultConnection")!;
    }

    public IDbConnection CreateConnection() => new MySqlConnection(_connectionString);
}