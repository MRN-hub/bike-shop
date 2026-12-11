using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using BikeShop.Data;
using BikeShop.Services;

namespace BikeShop.Views;

public partial class LoginPage : Page
{
    private readonly UserRepository userRepository = new();

    public LoginPage()
    {
        InitializeComponent();
        Loaded += (_, _) => LoginTextBox.Focus();
    }

    private void SignInButton_Click(object sender, RoutedEventArgs e)
    {
        SignIn();
    }

    private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            SignIn();
        }
    }

    private void SignIn()
    {
        var login = LoginTextBox.Text.Trim();
        var password = PasswordBox.Password;

        if (login.Length == 0 || password.Length == 0)
        {
            MessageService.ShowWarning("Введите логин и пароль, затем нажмите «Войти». Чтобы только просмотреть товары, нажмите «Войти как гость».");
            return;
        }

        try
        {
            var user = userRepository.Authenticate(login, password);
            if (user == null)
            {
                MessageService.ShowError("Неверный логин или пароль. Проверьте раскладку клавиатуры и регистр символов и повторите ввод.");
                PasswordBox.Clear();
                PasswordBox.Focus();
                return;
            }

            Session.SignIn(user);
            OpenProducts();
        }
        catch (Exception exception) when (exception is Microsoft.Data.SqlClient.SqlException or InvalidOperationException)
        {
            MessageService.ShowDatabaseError(exception);
        }
    }

    private void GuestButton_Click(object sender, RoutedEventArgs e)
    {
        Session.SignInAsGuest();
        OpenProducts();
    }

    private void OpenProducts()
    {
        ((MainWindow)Window.GetWindow(this)).ShowProductsAfterSignIn();
    }
}
