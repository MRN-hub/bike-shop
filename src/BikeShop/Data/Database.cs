using Microsoft.Data.SqlClient;

namespace BikeShop.Data;

/// <summary>Единая точка получения подключения к базе данных BikeShopDb.</summary>
public static class Database
{
    // Строку подключения можно переопределить переменной окружения BIKESHOP_CONNECTION.
    private const string DefaultConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=BikeShopDb;Trusted_Connection=True;TrustServerCertificate=True;";

    public static string ConnectionString =>
        Environment.GetEnvironmentVariable("BIKESHOP_CONNECTION") ?? DefaultConnectionString;

    public static SqlConnection CreateConnection()
    {
        return new SqlConnection(ConnectionString);
    }
}
