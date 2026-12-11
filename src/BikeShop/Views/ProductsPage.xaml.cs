using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using BikeShop.Data;
using BikeShop.Models;
using BikeShop.Services;

namespace BikeShop.Views;

public partial class ProductsPage : Page
{
    private const string AllRangesText = "Все диапазоны";
    private const string NoSortText = "Без сортировки";

    private readonly ProductRepository productRepository = new();
    private List<Product> allProducts = new();
    private bool isInitialized;

    public ProductsPage()
    {
        InitializeComponent();

        SortComboBox.ItemsSource = new List<string>
        {
            NoSortText,
            "Количество на складе ↑",
            "Количество на складе ↓",
            "Цена ↑",
            "Цена ↓",
            "Скидка ↑",
            "Скидка ↓"
        };
        SortComboBox.SelectedIndex = 0;

        DiscountFilterComboBox.ItemsSource = new List<string>
        {
            AllRangesText,
            "0–11,99%",
            "12–18,99%",
            "19% и более"
        };
        DiscountFilterComboBox.SelectedIndex = 0;

        isInitialized = true;
        Loaded += (_, _) => LoadProducts();
    }

    private void LoadProducts()
    {
        try
        {
            allProducts = productRepository.GetAll();
            ApplyFilters();
        }
        catch (Exception exception) when (exception is Microsoft.Data.SqlClient.SqlException or InvalidOperationException)
        {
            MessageService.ShowDatabaseError(exception);
        }
    }

    // Поиск, фильтр и сортировка применяются вместе и сразу при любом изменении.
    private void ApplyFilters()
    {
        if (!isInitialized)
        {
            return;
        }

        IEnumerable<Product> query = allProducts;

        if (Session.CanSearchAndFilter)
        {
            query = ApplySearch(query);
            query = ApplyDiscountFilter(query);
            query = ApplySort(query);
        }

        var result = query.ToList();
        ProductsListBox.ItemsSource = result;
        EmptyText.Visibility = result.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private IEnumerable<Product> ApplySearch(IEnumerable<Product> query)
    {
        var text = SearchTextBox.Text.Trim();
        if (text.Length == 0)
        {
            return query;
        }

        // Поиск по всем текстовым полям одновременно, без учёта регистра.
        return query.Where(product => new[]
        {
            product.Article,
            product.ProductName,
            product.CategoryName,
            product.Description,
            product.ManufacturerName,
            product.SupplierName,
            product.UnitName
        }.Any(field => field.Contains(text, StringComparison.CurrentCultureIgnoreCase)));
    }

    private IEnumerable<Product> ApplyDiscountFilter(IEnumerable<Product> query)
    {
        return DiscountFilterComboBox.SelectedIndex switch
        {
            1 => query.Where(product => product.DiscountPercent < 12),
            2 => query.Where(product => product.DiscountPercent >= 12 && product.DiscountPercent < 19),
            3 => query.Where(product => product.DiscountPercent >= 19),
            _ => query
        };
    }

    private IEnumerable<Product> ApplySort(IEnumerable<Product> query)
    {
        return SortComboBox.SelectedIndex switch
        {
            1 => query.OrderBy(product => product.StockQuantity),
            2 => query.OrderByDescending(product => product.StockQuantity),
            3 => query.OrderBy(product => product.FinalPrice),
            4 => query.OrderByDescending(product => product.FinalPrice),
            5 => query.OrderBy(product => product.DiscountPercent),
            6 => query.OrderByDescending(product => product.DiscountPercent),
            _ => query
        };
    }

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilters();

    private void Option_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFilters();

    private void OrdersButton_Click(object sender, RoutedEventArgs e)
    {
        NavigationService?.Navigate(new OrdersPage());
    }

    private void AddProductButton_Click(object sender, RoutedEventArgs e)
    {
        OpenEditor(null);
    }

    // Редактирование открывается по нажатию на товар (только администратор).
    private void ProductsListBox_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!Session.CanEdit || e.OriginalSource is not DependencyObject source)
        {
            return;
        }

        // Нажатие на кнопку «Удалить» редактирование не открывает.
        if (FindAncestor<Button>(source) != null)
        {
            return;
        }

        var item = FindAncestor<ListBoxItem>(source);
        if (item?.DataContext is Product product)
        {
            OpenEditor(product.ProductId);
        }
    }

    private void OpenEditor(int? productId)
    {
        if (ProductEditWindow.IsOpen)
        {
            MessageService.ShowWarning("Окно редактирования товара уже открыто. Завершите работу в нём, затем откройте следующий товар.");
            return;
        }

        var window = new ProductEditWindow(productId) { Owner = Window.GetWindow(this) };
        if (window.ShowDialog() == true)
        {
            LoadProducts();
        }
    }

    private void DeleteProductButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: int productId })
        {
            return;
        }

        try
        {
            if (productRepository.IsInAnyOrder(productId))
            {
                MessageService.ShowWarning("Этот товар входит в заказ, поэтому его нельзя удалить. Сначала удалите или измените заказ, в котором он указан.");
                return;
            }

            if (!MessageService.Confirm("Удалить выбранный товар? Это действие необратимо."))
            {
                return;
            }

            var product = productRepository.GetById(productId);
            productRepository.Delete(productId);
            ImageService.DeleteProductImage(product?.ImagePath);
            LoadProducts();
        }
        catch (Exception exception) when (exception is Microsoft.Data.SqlClient.SqlException or InvalidOperationException)
        {
            MessageService.ShowDatabaseError(exception);
        }
    }

    // OriginalSource может быть не визуальным элементом (например, Run), поэтому есть запасной путь по логическому дереву.
    private static T? FindAncestor<T>(DependencyObject? current) where T : DependencyObject
    {
        while (current != null)
        {
            if (current is T match)
            {
                return match;
            }

            current = current is Visual or Visual3D
                ? VisualTreeHelper.GetParent(current)
                : LogicalTreeHelper.GetParent(current);
        }

        return null;
    }
}
