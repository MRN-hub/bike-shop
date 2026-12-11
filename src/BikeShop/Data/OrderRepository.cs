using BikeShop.Models;
using Microsoft.Data.SqlClient;

namespace BikeShop.Data;

public class OrderRepository
{
    public List<Order> GetAll()
    {
        const string ordersSql = @"
SELECT o.OrderId, o.OrderDate, o.DeliveryDate, o.StatusId, st.StatusName, o.PickupPointId, pp.Address
FROM dbo.Orders AS o
JOIN dbo.OrderStatuses AS st ON st.StatusId = o.StatusId
JOIN dbo.PickupPoints  AS pp ON pp.PickupPointId = o.PickupPointId
ORDER BY o.OrderId";

        const string itemsSql = @"
SELECT oi.OrderId, oi.ProductId, p.Article, p.ProductName, oi.Quantity
FROM dbo.OrderItems AS oi
JOIN dbo.Products AS p ON p.ProductId = oi.ProductId
ORDER BY oi.OrderId, p.Article";

        var orders = new List<Order>();

        using var connection = Database.CreateConnection();
        connection.Open();

        using (var command = new SqlCommand(ordersSql, connection))
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                orders.Add(new Order
                {
                    OrderId = reader.GetInt32(0),
                    OrderDate = reader.GetDateTime(1),
                    DeliveryDate = reader.IsDBNull(2) ? null : reader.GetDateTime(2),
                    StatusId = reader.GetInt32(3),
                    StatusName = reader.GetString(4),
                    PickupPointId = reader.GetInt32(5),
                    PickupAddress = reader.GetString(6)
                });
            }
        }

        var byId = orders.ToDictionary(order => order.OrderId);
        using (var command = new SqlCommand(itemsSql, connection))
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                if (byId.TryGetValue(reader.GetInt32(0), out var order))
                {
                    order.Items.Add(new OrderItem
                    {
                        ProductId = reader.GetInt32(1),
                        Article = reader.GetString(2),
                        ProductName = reader.GetString(3),
                        Quantity = reader.GetInt32(4)
                    });
                }
            }
        }

        return orders;
    }

    public void Insert(Order order)
    {
        const string sql = @"
INSERT INTO dbo.Orders (OrderDate, DeliveryDate, StatusId, PickupPointId)
VALUES (@orderDate, @deliveryDate, @statusId, @pickupPointId);
SELECT CAST(SCOPE_IDENTITY() AS INT);";

        using var connection = Database.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();

        using var command = new SqlCommand(sql, connection, transaction);
        AddOrderParameters(command, order);
        var newId = Convert.ToInt32(command.ExecuteScalar());

        InsertItems(connection, transaction, newId, order.Items);
        transaction.Commit();
    }

    public void Update(Order order)
    {
        const string sql = @"
UPDATE dbo.Orders SET
    OrderDate = @orderDate, DeliveryDate = @deliveryDate,
    StatusId = @statusId, PickupPointId = @pickupPointId
WHERE OrderId = @id";

        using var connection = Database.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();

        using (var command = new SqlCommand(sql, connection, transaction))
        {
            AddOrderParameters(command, order);
            command.Parameters.AddWithValue("@id", order.OrderId);
            command.ExecuteNonQuery();
        }

        // Состав заказа перезаписывается целиком.
        using (var delete = new SqlCommand("DELETE FROM dbo.OrderItems WHERE OrderId = @id", connection, transaction))
        {
            delete.Parameters.AddWithValue("@id", order.OrderId);
            delete.ExecuteNonQuery();
        }

        InsertItems(connection, transaction, order.OrderId, order.Items);
        transaction.Commit();
    }

    public void Delete(int orderId)
    {
        // Строки состава удаляются каскадно (ON DELETE CASCADE).
        using var connection = Database.CreateConnection();
        using var command = new SqlCommand("DELETE FROM dbo.Orders WHERE OrderId = @id", connection);
        command.Parameters.AddWithValue("@id", orderId);
        connection.Open();
        command.ExecuteNonQuery();
    }

    private static void AddOrderParameters(SqlCommand command, Order order)
    {
        command.Parameters.AddWithValue("@orderDate", order.OrderDate.Date);
        command.Parameters.AddWithValue("@deliveryDate", (object?)order.DeliveryDate?.Date ?? DBNull.Value);
        command.Parameters.AddWithValue("@statusId", order.StatusId);
        command.Parameters.AddWithValue("@pickupPointId", order.PickupPointId);
    }

    private static void InsertItems(SqlConnection connection, SqlTransaction transaction, int orderId, List<OrderItem> items)
    {
        foreach (var item in items)
        {
            using var command = new SqlCommand(
                "INSERT INTO dbo.OrderItems (OrderId, ProductId, Quantity) VALUES (@orderId, @productId, @quantity)",
                connection,
                transaction);
            command.Parameters.AddWithValue("@orderId", orderId);
            command.Parameters.AddWithValue("@productId", item.ProductId);
            command.Parameters.AddWithValue("@quantity", item.Quantity);
            command.ExecuteNonQuery();
        }
    }
}
