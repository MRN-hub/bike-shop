using System.Windows;
using System.Windows.Threading;
using BikeShop.Services;

namespace BikeShop;

public partial class App : Application
{
    // Последняя линия защиты: непредвиденная ошибка не должна приводить к аварийному завершению.
    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageService.ShowError(
            "В приложении произошла непредвиденная ошибка. Повторите действие; " +
            "если ошибка повторяется, обратитесь к администратору.\n\nПодробности: " + e.Exception.Message);
        e.Handled = true;
    }
}
