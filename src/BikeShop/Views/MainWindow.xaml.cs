using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using BikeShop.Services;

namespace BikeShop.Views;

public partial class MainWindow : Window
{
    // После входа/выхода журнал навигации очищается, чтобы «Назад» не возвращал в предыдущий сеанс.
    private bool clearHistoryOnNextNavigation;

    public MainWindow()
    {
        InitializeComponent();
        MainFrame.Navigate(new LoginPage());
    }

    /// <summary>Переход на список товаров после успешного входа или входа гостем.</summary>
    public void ShowProductsAfterSignIn()
    {
        clearHistoryOnNextNavigation = true;
        MainFrame.Navigate(new ProductsPage());
    }

    private void MainFrame_Navigated(object sender, NavigationEventArgs e)
    {
        if (clearHistoryOnNextNavigation)
        {
            while (MainFrame.CanGoBack)
            {
                MainFrame.RemoveBackEntry();
            }

            clearHistoryOnNextNavigation = false;
        }

        // Заголовок окна соответствует назначению текущей страницы.
        if (e.Content is Page page)
        {
            Title = page.Title;
        }

        var isLoginPage = e.Content is LoginPage;
        UserPanel.Visibility = isLoginPage ? Visibility.Collapsed : Visibility.Visible;
        UserNameText.Text = Session.DisplayName;
        BackButton.Visibility = MainFrame.CanGoBack ? Visibility.Visible : Visibility.Collapsed;
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        if (MainFrame.CanGoBack)
        {
            MainFrame.GoBack();
        }
    }

    private void LogoutButton_Click(object sender, RoutedEventArgs e)
    {
        Session.SignOut();
        clearHistoryOnNextNavigation = true;
        MainFrame.Navigate(new LoginPage());
    }
}
