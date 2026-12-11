using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using BikeShop.Data;
using BikeShop.Models;
using BikeShop.Services;

namespace BikeShop.Views;

public partial class OrdersPage : Page
{
    private readonly OrderRepository orderRepository = new();

    public OrdersPage()
    {
        InitializeComponent();
        Loaded += (_, _) => LoadOrders();
    }

    private void LoadOrders()
    {
        try
        {
            var orders = orderRepository.GetAll();
            OrdersListBox.ItemsSource = orders;
            EmptyText.Visibility = orders.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (Exception exception) when (exception is Microsoft.Data.SqlClient.SqlException or InvalidOperationException)
        {
            MessageService.ShowDatabaseError(exception);
        }
    }

    private void AddOrderButton_Click(object sender, RoutedEventArgs e)
    {
        OpenEditor(null);
    }

    // Редактирование открывается по нажатию на заказ (только администратор).
    private void OrdersListBox_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!Session.CanEdit || e.OriginalSource is not DependencyObject source)
        {
            return;
        }

        if (FindAncestor<Button>(source) != null)
        {
            return;
        }

        var item = FindAncestor<ListBoxItem>(source);
        if (item?.DataContext is Order order)
        {
            OpenEditor(order);
        }
    }

    private void OpenEditor(Order? order)
    {
        var window = new OrderEditWindow(order) { Owner = Window.GetWindow(this) };
        if (window.ShowDialog() == true)
        {
            LoadOrders();
        }
    }

    private void DeleteOrderButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: int orderId })
        {
            return;
        }

        if (!MessageService.Confirm($"Удалить заказ № {orderId}? Это действие необратимо."))
        {
            return;
        }

        try
        {
            orderRepository.Delete(orderId);
            LoadOrders();
        }
        catch (Exception exception) when (exception is Microsoft.Data.SqlClient.SqlException or InvalidOperationException)
        {
            MessageService.ShowDatabaseError(exception);
        }
    }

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
