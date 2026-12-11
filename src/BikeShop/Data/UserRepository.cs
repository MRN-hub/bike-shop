using BikeShop.Models;
using Microsoft.Data.SqlClient;

namespace BikeShop.Data;

public class UserRepository
{
    /// <summary>Возвращает пользователя при верной паре логин/пароль, иначе null.</summary>
    public User? Authenticate(string login, string password)
    {
        const string sql = @"
SELECT u.UserId, u.Surname, u.FirstName, u.Patronymic, r.RoleName
FROM dbo.Users AS u
JOIN dbo.Roles AS r ON r.RoleId = u.RoleId
WHERE u.Login = @login AND u.Password = @password";

        using var connection = Database.CreateConnection();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@login", login);
        command.Parameters.AddWithValue("@password", password);
        connection.Open();

        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return new User
        {
            UserId = reader.GetInt32(0),
            Surname = reader.GetString(1),
            FirstName = reader.GetString(2),
            Patronymic = reader.IsDBNull(3) ? null : reader.GetString(3),
            RoleName = reader.GetString(4)
        };
    }
}
