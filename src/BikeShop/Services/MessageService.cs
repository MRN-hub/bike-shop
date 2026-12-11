using System.Windows;

namespace BikeShop.Services;

/// <summary>Окна сообщений с подходящими заголовками и пиктограммами.</summary>
public static class MessageService
{
    public static void ShowError(string text)
    {
        MessageBox.Show(text, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
    }

    public static void ShowWarning(string text)
    {
        MessageBox.Show(text, "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    public static void ShowInfo(string text)
    {
        MessageBox.Show(text, "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    /// <summary>Подтверждение необратимой операции.</summary>
    public static bool Confirm(string text)
    {
        var result = MessageBox.Show(
            text,
            "Подтверждение",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);
        return result == MessageBoxResult.Yes;
    }

    public static void ShowDatabaseError(Exception exception)
    {
        ShowError(
            "Не удалось выполнить операцию с базой данных.\n\n" +
            "Проверьте, что SQL Server запущен, база BikeShopDb создана скриптом db/schema.sql, " +
            "а строка подключения верна, затем повторите действие.\n\n" +
            "Подробности: " + exception.Message);
    }
}
