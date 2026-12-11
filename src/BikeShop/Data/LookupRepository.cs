using BikeShop.Models;
using Microsoft.Data.SqlClient;

namespace BikeShop.Data;

/// <summary>Чтение справочников для выпадающих списков.</summary>
public class LookupRepository
{
    public List<LookupItem> GetCategories() => Load("Categories", "CategoryId", "CategoryName");

    public List<LookupItem> GetManufacturers() => Load("Manufacturers", "ManufacturerId", "ManufacturerName");

    public List<LookupItem> GetSuppliers() => Load("Suppliers", "SupplierId", "SupplierName");

    public List<LookupItem> GetUnits() => Load("Units", "UnitId", "UnitName");

    public List<LookupItem> GetOrderStatuses() => Load("OrderStatuses", "StatusId", "StatusName");

    public List<LookupItem> GetPickupPoints() => Load("PickupPoints", "PickupPointId", "Address");

    // Имена таблиц и столбцов задаются только константами выше, не вводятся пользователем.
    private static List<LookupItem> Load(string table, string idColumn, string nameColumn)
    {
        var sql = $"SELECT {idColumn}, {nameColumn} FROM dbo.{table} ORDER BY {nameColumn}";
        var result = new List<LookupItem>();

        using var connection = Database.CreateConnection();
        using var command = new SqlCommand(sql, connection);
        connection.Open();

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new LookupItem { Id = reader.GetInt32(0), Name = reader.GetString(1) });
        }

        return result;
    }
}
