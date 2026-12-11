using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using BikeShop.Data;
using BikeShop.Models;
using BikeShop.Services;

namespace BikeShop.Views;

public partial class OrderEditWindow : Window
{
    private readonly OrderRepository orderRepository = new();
    private readonly LookupRepository lookupRepository = new();
    private readonly ObservableCollection<OrderItem> items = new();
    private readonly Order order;
    private readonly bool isNew;

    public OrderEditWindow(Order? existingOrder)
    {
        InitializeComponent();

        isNew = existingOrder == null;
        order = existingOrder ?? new Order { OrderDate = DateTime.Today };
        Title = isNew ? "Магазин велосипедов — Добавление заказа" : "Магазин велосипедов — Редактирование заказа";
        HeaderText.Text = isNew ? "Новый заказ" : "Редактирование заказа";

        ItemsListBox.ItemsSource = items;

        try
        {
            StatusComboBox.ItemsSource = lookupRepository.GetOrderStatuses();
            PickupPointComboBox.ItemsSource = lookupRepository.GetPickupPoints();

            // В выпадающем списке товаров показываем «артикул — наименование».
            ProductComboBox.ItemsSource = new ProductRepository().GetAll()
                .Select(product => new LookupItem { Id = product.ProductId, Name = $"{product.Article} — {product.ProductName}" })
                .ToList();
            ProductComboBox.DisplayMemberPath = "Name";
        }
        catch (Exception exception) when (exception is Microsoft.Data.SqlClient.SqlException or InvalidOperationException)
        {
            MessageService.ShowDatabaseError(exception);
        }

        FillForm();
    }

    private void FillForm()
    {
        IdPanel.Visibility = isNew ? Visibility.Collapsed : Visibility.Visible;
        IdTextBox.Text = order.OrderId.ToString(CultureInfo.InvariantCulture);
        OrderDatePicker.SelectedDate = order.OrderDate;
        DeliveryDatePicker.SelectedDate = order.DeliveryDate;

        foreach (var item in order.Items)
        {
            items.Add(new OrderItem
            {
                ProductId = item.ProductId,
                Article = item.Article,
                ProductName = item.ProductName,
                Quantity = item.Quantity
            });
        }

        if (!isNew)
        {
            StatusComboBox.SelectedItem = ((IEnumerable<LookupItem>)StatusComboBox.ItemsSource)
                .FirstOrDefault(status => status.Id == order.StatusId);
            PickupPointComboBox.SelectedItem = ((IEnumerable<LookupItem>)PickupPointComboBox.ItemsSource)
                .FirstOrDefault(point => point.Id == order.PickupPointId);
        }
    }

    private void AddItemButton_Click(object sender, RoutedEventArgs e)
    {
        if (ProductComboBox.SelectedItem is not LookupItem productItem)
        {
            MessageService.ShowWarning("Выберите артикул товара из списка, затем нажмите «Добавить».");
            return;
        }

        if (!int.TryParse(QuantityTextBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var quantity)
            || quantity <= 0)
        {
            MessageService.ShowWarning("Количество должно быть целым числом больше нуля.");
            return;
        }

        var existing = items.FirstOrDefault(item => item.ProductId == productItem.Id);
        if (existing != null)
        {
            // Повторный выбор того же товара увеличивает количество в существующей строке.
            var index = items.IndexOf(existing);
            items[index] = new OrderItem
            {
                ProductId = existing.ProductId,
                Article = existing.Article,
                ProductName = existing.ProductName,
                Quantity = existing.Quantity + quantity
            };
        }
        else
        {
            var parts = productItem.Name.Split(" — ", 2);
            items.Add(new OrderItem
            {
                ProductId = productItem.Id,
                Article = parts[0],
                ProductName = parts.Length > 1 ? parts[1] : string.Empty,
                Quantity = quantity
            });
        }

        QuantityTextBox.Text = "1";
    }

    private void RemoveItemButton_Click(object sender, RoutedEventArgs e)
    {
        if (ItemsListBox.SelectedItem is not OrderItem selected)
        {
            MessageService.ShowWarning("Выберите в списке товар, который нужно убрать из заказа.");
            return;
        }

        items.Remove(selected);
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (items.Count == 0)
        {
            MessageService.ShowWarning("В заказе нет товаров. Выберите артикул, укажите количество и нажмите «Добавить».");
            return;
        }

        if (StatusComboBox.SelectedItem is not LookupItem status)
        {
            MessageService.ShowWarning("Выберите статус заказа из списка.");
            return;
        }

        if (PickupPointComboBox.SelectedItem is not LookupItem pickupPoint)
        {
            MessageService.ShowWarning("Выберите адрес пункта выдачи из списка.");
            return;
        }

        if (OrderDatePicker.SelectedDate is not DateTime orderDate)
        {
            MessageService.ShowWarning("Укажите дату заказа.");
            return;
        }

        var deliveryDate = DeliveryDatePicker.SelectedDate;
        if (deliveryDate.HasValue && deliveryDate.Value < orderDate)
        {
            MessageService.ShowWarning("Дата выдачи не может быть раньше даты заказа. Исправьте одну из дат.");
            return;
        }

        order.OrderDate = orderDate;
        order.DeliveryDate = deliveryDate;
        order.StatusId = status.Id;
        order.PickupPointId = pickupPoint.Id;
        order.Items = items.ToList();

        try
        {
            if (isNew)
            {
                orderRepository.Insert(order);
            }
            else
            {
                orderRepository.Update(order);
            }

            DialogResult = true;
        }
        catch (Exception exception) when (exception is Microsoft.Data.SqlClient.SqlException or InvalidOperationException)
        {
            MessageService.ShowDatabaseError(exception);
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
