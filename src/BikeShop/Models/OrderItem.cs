namespace BikeShop.Models;

/// <summary>Строка состава заказа.</summary>
public class OrderItem
{
    public int ProductId { get; set; }

    public string Article { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public string DisplayText => $"{Article} — {ProductName} × {Quantity}";
}
