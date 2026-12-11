using System.Globalization;
using System.Windows;
using System.Windows.Media;
using BikeShop.Services;

namespace BikeShop.Models;

public class Product
{
    private static readonly CultureInfo RuCulture = CultureInfo.GetCultureInfo("ru-RU");
    private static readonly Brush DiscountBrush = CreateBrush("#483D8B");
    private static readonly Brush OutOfStockBrush = CreateBrush("#D3D3D3");

    public int ProductId { get; set; }

    public string Article { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public int CategoryId { get; set; }

    public string CategoryName { get; set; } = string.Empty;

    public int ManufacturerId { get; set; }

    public string ManufacturerName { get; set; } = string.Empty;

    public int SupplierId { get; set; }

    public string SupplierName { get; set; } = string.Empty;

    public int UnitId { get; set; }

    public string UnitName { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public int DiscountPercent { get; set; }

    public int StockQuantity { get; set; }

    public string Description { get; set; } = string.Empty;

    /// <summary>Относительный путь к фото (в БД хранится только путь).</summary>
    public string? ImagePath { get; set; }

    // ---- Свойства для отображения в списке ----

    public decimal FinalPrice => Math.Round(Price * (100 - DiscountPercent) / 100m, 2);

    public bool HasDiscount => DiscountPercent > 0;

    public string PriceText => Price.ToString("N2", RuCulture) + " ₽";

    public string FinalPriceText => FinalPrice.ToString("N2", RuCulture) + " ₽";

    public string DiscountText => DiscountPercent + "%";

    // Старая цена показывается (перечёркнутой) только при наличии скидки.
    public Visibility OldPriceVisibility => HasDiscount ? Visibility.Visible : Visibility.Collapsed;

    // Если скидки нет, цена одна и выводится обычным чёрным шрифтом.
    public Visibility PlainPriceVisibility => HasDiscount ? Visibility.Collapsed : Visibility.Visible;

    public Visibility FinalPriceVisibility => HasDiscount ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>Нет на складе — серый фон; скидка больше 15 % — фон #483D8B.</summary>
    public Brush RowBackground
    {
        get
        {
            if (StockQuantity <= 0)
            {
                return OutOfStockBrush;
            }

            return DiscountPercent > 15 ? DiscountBrush : Brushes.White;
        }
    }

    // На тёмно-фиолетовом фоне основной текст делаем светлым для читаемости.
    public Brush RowForeground =>
        StockQuantity > 0 && DiscountPercent > 15 ? Brushes.White : Brushes.Black;

    public ImageSource Photo => ImageService.LoadImage(ImagePath);

    private static Brush CreateBrush(string hex)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        return brush;
    }
}
