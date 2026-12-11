using System.Globalization;

namespace BikeShop.Models;

public class Order
{
    public int OrderId { get; set; }

    public DateTime OrderDate { get; set; }

    public DateTime? DeliveryDate { get; set; }

    public int StatusId { get; set; }

    public string StatusName { get; set; } = string.Empty;

    public int PickupPointId { get; set; }

    public string PickupAddress { get; set; } = string.Empty;

    public List<OrderItem> Items { get; set; } = new();

    public string ArticlesText =>
        string.Join(", ", Items.Select(item => $"{item.Article} (×{item.Quantity})"));

    public string OrderDateText => OrderDate.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);

    public string DeliveryDateText =>
        DeliveryDate.HasValue ? DeliveryDate.Value.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) : "—";
}
