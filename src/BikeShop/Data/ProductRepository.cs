using BikeShop.Models;
using Microsoft.Data.SqlClient;

namespace BikeShop.Data;

public class ProductRepository
{
    private const string SelectSql = @"
SELECT p.ProductId, p.Article, p.ProductName,
       p.CategoryId, c.CategoryName,
       p.ManufacturerId, m.ManufacturerName,
       p.SupplierId, s.SupplierName,
       p.UnitId, u.UnitName,
       p.Price, p.DiscountPercent, p.StockQuantity, p.Description, p.ImagePath
FROM dbo.Products AS p
JOIN dbo.Categories    AS c ON c.CategoryId = p.CategoryId
JOIN dbo.Manufacturers AS m ON m.ManufacturerId = p.ManufacturerId
JOIN dbo.Suppliers     AS s ON s.SupplierId = p.SupplierId
JOIN dbo.Units         AS u ON u.UnitId = p.UnitId";

    public List<Product> GetAll()
    {
        var result = new List<Product>();

        using var connection = Database.CreateConnection();
        using var command = new SqlCommand(SelectSql + " ORDER BY p.ProductId", connection);
        connection.Open();

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(ReadProduct(reader));
        }

        return result;
    }

    public Product? GetById(int productId)
    {
        using var connection = Database.CreateConnection();
        using var command = new SqlCommand(SelectSql + " WHERE p.ProductId = @id", connection);
        command.Parameters.AddWithValue("@id", productId);
        connection.Open();

        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadProduct(reader) : null;
    }

    /// <summary>Добавляет товар; ID вычисляется как максимальный в БД + 1. Возвращает новый ID.</summary>
    public int Insert(Product product)
    {
        const string sql = @"
DECLARE @newId INT = (SELECT ISNULL(MAX(ProductId), 0) + 1 FROM dbo.Products WITH (UPDLOCK, HOLDLOCK));
INSERT INTO dbo.Products
    (ProductId, Article, ProductName, CategoryId, ManufacturerId, SupplierId, UnitId,
     Price, DiscountPercent, StockQuantity, Description, ImagePath)
VALUES
    (@newId, @article, @name, @categoryId, @manufacturerId, @supplierId, @unitId,
     @price, @discount, @stock, @description, @imagePath);
SELECT @newId;";

        using var connection = Database.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        using var command = new SqlCommand(sql, connection, transaction);
        AddParameters(command, product);

        var newId = Convert.ToInt32(command.ExecuteScalar());
        transaction.Commit();
        return newId;
    }

    public void Update(Product product)
    {
        const string sql = @"
UPDATE dbo.Products SET
    Article = @article, ProductName = @name, CategoryId = @categoryId,
    ManufacturerId = @manufacturerId, SupplierId = @supplierId, UnitId = @unitId,
    Price = @price, DiscountPercent = @discount, StockQuantity = @stock,
    Description = @description, ImagePath = @imagePath
WHERE ProductId = @id";

        using var connection = Database.CreateConnection();
        using var command = new SqlCommand(sql, connection);
        AddParameters(command, product);
        command.Parameters.AddWithValue("@id", product.ProductId);
        connection.Open();
        command.ExecuteNonQuery();
    }

    public void Delete(int productId)
    {
        using var connection = Database.CreateConnection();
        using var command = new SqlCommand("DELETE FROM dbo.Products WHERE ProductId = @id", connection);
        command.Parameters.AddWithValue("@id", productId);
        connection.Open();
        command.ExecuteNonQuery();
    }

    /// <summary>Проверяет, входит ли товар хотя бы в один заказ.</summary>
    public bool IsInAnyOrder(int productId)
    {
        using var connection = Database.CreateConnection();
        using var command = new SqlCommand(
            "SELECT COUNT(*) FROM dbo.OrderItems WHERE ProductId = @id", connection);
        command.Parameters.AddWithValue("@id", productId);
        connection.Open();
        return Convert.ToInt32(command.ExecuteScalar()) > 0;
    }

    public bool ArticleExists(string article, int excludeProductId)
    {
        using var connection = Database.CreateConnection();
        using var command = new SqlCommand(
            "SELECT COUNT(*) FROM dbo.Products WHERE Article = @article AND ProductId <> @id", connection);
        command.Parameters.AddWithValue("@article", article);
        command.Parameters.AddWithValue("@id", excludeProductId);
        connection.Open();
        return Convert.ToInt32(command.ExecuteScalar()) > 0;
    }

    private static void AddParameters(SqlCommand command, Product product)
    {
        command.Parameters.AddWithValue("@article", product.Article);
        command.Parameters.AddWithValue("@name", product.ProductName);
        command.Parameters.AddWithValue("@categoryId", product.CategoryId);
        command.Parameters.AddWithValue("@manufacturerId", product.ManufacturerId);
        command.Parameters.AddWithValue("@supplierId", product.SupplierId);
        command.Parameters.AddWithValue("@unitId", product.UnitId);
        command.Parameters.Add(new SqlParameter("@price", System.Data.SqlDbType.Decimal)
        {
            Precision = 10,
            Scale = 2,
            Value = product.Price
        });
        command.Parameters.AddWithValue("@discount", product.DiscountPercent);
        command.Parameters.AddWithValue("@stock", product.StockQuantity);
        command.Parameters.AddWithValue("@description", product.Description);
        command.Parameters.AddWithValue("@imagePath", (object?)product.ImagePath ?? DBNull.Value);
    }

    private static Product ReadProduct(SqlDataReader reader)
    {
        return new Product
        {
            ProductId = reader.GetInt32(0),
            Article = reader.GetString(1),
            ProductName = reader.GetString(2),
            CategoryId = reader.GetInt32(3),
            CategoryName = reader.GetString(4),
            ManufacturerId = reader.GetInt32(5),
            ManufacturerName = reader.GetString(6),
            SupplierId = reader.GetInt32(7),
            SupplierName = reader.GetString(8),
            UnitId = reader.GetInt32(9),
            UnitName = reader.GetString(10),
            Price = reader.GetDecimal(11),
            DiscountPercent = reader.GetInt32(12),
            StockQuantity = reader.GetInt32(13),
            Description = reader.IsDBNull(14) ? string.Empty : reader.GetString(14),
            ImagePath = reader.IsDBNull(15) ? null : reader.GetString(15)
        };
    }
}
