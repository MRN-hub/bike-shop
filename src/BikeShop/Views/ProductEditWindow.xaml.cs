using System.Globalization;
using System.Windows;
using BikeShop.Data;
using BikeShop.Models;
using BikeShop.Services;
using Microsoft.Win32;

namespace BikeShop.Views;

public partial class ProductEditWindow : Window
{
    private static readonly CultureInfo RuCulture = CultureInfo.GetCultureInfo("ru-RU");

    private readonly ProductRepository productRepository = new();
    private readonly LookupRepository lookupRepository = new();
    private readonly Product product;
    private readonly bool isNew;

    // Путь к новому изображению, выбранному пользователем (ещё не сохранённому в папку приложения).
    private string? selectedImageSourcePath;

    /// <summary>Признак открытого окна редактирования: одновременно можно править только один товар.</summary>
    public static bool IsOpen { get; private set; }

    public ProductEditWindow(int? productId)
    {
        InitializeComponent();
        IsOpen = true;
        Closed += (_, _) => IsOpen = false;

        isNew = productId == null;
        Title = isNew ? "Магазин велосипедов — Добавление товара" : "Магазин велосипедов — Редактирование товара";
        HeaderText.Text = isNew ? "Новый товар" : "Редактирование товара";

        try
        {
            CategoryComboBox.ItemsSource = lookupRepository.GetCategories();
            ManufacturerComboBox.ItemsSource = lookupRepository.GetManufacturers();
            SupplierComboBox.ItemsSource = lookupRepository.GetSuppliers();
            UnitComboBox.ItemsSource = lookupRepository.GetUnits();

            // Данные редактируемого товара подгружаются из БД заново, чтобы значения были актуальными.
            product = isNew ? new Product() : productRepository.GetById(productId!.Value) ?? new Product();
        }
        catch (Exception exception) when (exception is Microsoft.Data.SqlClient.SqlException or InvalidOperationException)
        {
            MessageService.ShowDatabaseError(exception);
            product = new Product();
        }

        FillForm();
    }

    private void FillForm()
    {
        // ID при добавлении не показывается, при редактировании доступен только для чтения.
        IdPanel.Visibility = isNew ? Visibility.Collapsed : Visibility.Visible;
        IdTextBox.Text = product.ProductId.ToString(CultureInfo.InvariantCulture);

        PhotoImage.Source = ImageService.LoadImage(product.ImagePath);

        if (isNew)
        {
            return;
        }

        ArticleTextBox.Text = product.Article;
        NameTextBox.Text = product.ProductName;
        DescriptionTextBox.Text = product.Description;
        PriceTextBox.Text = product.Price.ToString("0.00", RuCulture);
        StockTextBox.Text = product.StockQuantity.ToString(CultureInfo.InvariantCulture);
        DiscountTextBox.Text = product.DiscountPercent.ToString(CultureInfo.InvariantCulture);

        SelectById(CategoryComboBox, product.CategoryId);
        SelectById(ManufacturerComboBox, product.ManufacturerId);
        SelectById(SupplierComboBox, product.SupplierId);
        SelectById(UnitComboBox, product.UnitId);
    }

    private static void SelectById(System.Windows.Controls.ComboBox comboBox, int id)
    {
        comboBox.SelectedItem = ((IEnumerable<LookupItem>)comboBox.ItemsSource).FirstOrDefault(item => item.Id == id);
    }

    private void ChoosePhotoButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Выберите изображение товара",
            Filter = "Изображения (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp"
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            // Проверяем, что файл действительно читается как изображение.
            var preview = new System.Windows.Media.Imaging.BitmapImage();
            preview.BeginInit();
            preview.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            preview.UriSource = new Uri(dialog.FileName, UriKind.Absolute);
            preview.EndInit();
            preview.Freeze();

            PhotoImage.Source = preview;
            selectedImageSourcePath = dialog.FileName;
        }
        catch (Exception)
        {
            MessageService.ShowError("Не удалось открыть выбранный файл как изображение. Выберите файл формата PNG, JPG или BMP.");
            PhotoImage.Source = ImageService.LoadImage(product.ImagePath);
            selectedImageSourcePath = null;
        }
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadForm(out var errorText))
        {
            MessageService.ShowWarning(errorText);
            return;
        }

        var oldImagePath = product.ImagePath;
        string? newImagePath = null;

        try
        {
            if (productRepository.ArticleExists(product.Article, isNew ? 0 : product.ProductId))
            {
                MessageService.ShowWarning($"Товар с артикулом «{product.Article}» уже существует. Укажите другой артикул.");
                return;
            }

            if (selectedImageSourcePath != null)
            {
                newImagePath = ImageService.SaveProductImage(selectedImageSourcePath);
                product.ImagePath = newImagePath;
            }

            if (isNew)
            {
                productRepository.Insert(product);
            }
            else
            {
                productRepository.Update(product);
            }

            // Старое фото удаляется из папки только после успешной записи в БД.
            if (newImagePath != null)
            {
                ImageService.DeleteProductImage(oldImagePath);
            }

            DialogResult = true;
        }
        catch (Exception exception) when (exception is Microsoft.Data.SqlClient.SqlException or InvalidOperationException or System.IO.IOException)
        {
            if (newImagePath != null)
            {
                ImageService.DeleteProductImage(newImagePath);
                product.ImagePath = oldImagePath;
            }

            MessageService.ShowDatabaseError(exception);
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    /// <summary>Проверяет поля формы и переносит значения в объект товара.</summary>
    private bool TryReadForm(out string errorText)
    {
        errorText = string.Empty;

        var article = ArticleTextBox.Text.Trim();
        var name = NameTextBox.Text.Trim();

        if (article.Length == 0)
        {
            errorText = "Укажите артикул товара.";
            return false;
        }

        if (name.Length == 0)
        {
            errorText = "Укажите наименование товара.";
            return false;
        }

        if (CategoryComboBox.SelectedItem is not LookupItem category)
        {
            errorText = "Выберите категорию товара из списка.";
            return false;
        }

        if (ManufacturerComboBox.SelectedItem is not LookupItem manufacturer)
        {
            errorText = "Выберите производителя из списка.";
            return false;
        }

        if (SupplierComboBox.SelectedItem is not LookupItem supplier)
        {
            errorText = "Выберите поставщика из списка.";
            return false;
        }

        if (UnitComboBox.SelectedItem is not LookupItem unit)
        {
            errorText = "Выберите единицу измерения из списка.";
            return false;
        }

        var priceText = PriceTextBox.Text.Trim().Replace('.', ',');
        if (!decimal.TryParse(priceText, NumberStyles.Number, RuCulture, out var price))
        {
            errorText = "Цена должна быть числом, например 12500,50. Исправьте значение в поле «Цена».";
            return false;
        }

        if (price < 0)
        {
            errorText = "Цена не может быть отрицательной. Введите значение 0 или больше.";
            return false;
        }

        if (Math.Round(price, 2) != price)
        {
            errorText = "В цене допускается не более двух знаков после запятой (сотые доли).";
            return false;
        }

        if (price > 99999999.99m)
        {
            errorText = "Цена слишком велика. Максимально допустимое значение — 99 999 999,99.";
            return false;
        }

        if (!int.TryParse(StockTextBox.Text.Trim(), NumberStyles.Integer, RuCulture, out var stock))
        {
            errorText = "Количество на складе должно быть целым числом, например 10.";
            return false;
        }

        if (stock < 0)
        {
            errorText = "Количество на складе не может быть отрицательным. Введите значение 0 или больше.";
            return false;
        }

        if (!int.TryParse(DiscountTextBox.Text.Trim(), NumberStyles.Integer, RuCulture, out var discount)
            || discount is < 0 or > 100)
        {
            errorText = "Скидка должна быть целым числом от 0 до 100.";
            return false;
        }

        product.Article = article;
        product.ProductName = name;
        product.CategoryId = category.Id;
        product.ManufacturerId = manufacturer.Id;
        product.SupplierId = supplier.Id;
        product.UnitId = unit.Id;
        product.Description = DescriptionTextBox.Text.Trim();
        product.Price = price;
        product.StockQuantity = stock;
        product.DiscountPercent = discount;
        return true;
    }
}
