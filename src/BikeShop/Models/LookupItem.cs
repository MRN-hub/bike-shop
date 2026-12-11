namespace BikeShop.Models;

/// <summary>Элемент справочника для выпадающих списков (категория, поставщик, статус и т. д.).</summary>
public class LookupItem
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;
}
