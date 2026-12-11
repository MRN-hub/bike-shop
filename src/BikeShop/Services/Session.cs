using System.Windows;
using BikeShop.Models;

namespace BikeShop.Services;

public enum UserRole
{
    Guest,
    Client,
    Manager,
    Administrator
}

/// <summary>Текущий пользователь и права доступа, вытекающие из его роли.</summary>
public static class Session
{
    public static User? CurrentUser { get; private set; }

    public static UserRole Role { get; private set; } = UserRole.Guest;

    public static string DisplayName => CurrentUser?.FullName ?? "Гость";

    // Поиск, сортировка и фильтрация доступны менеджеру и администратору.
    public static bool CanSearchAndFilter => Role is UserRole.Manager or UserRole.Administrator;

    public static bool CanViewOrders => Role is UserRole.Manager or UserRole.Administrator;

    public static bool CanEdit => Role == UserRole.Administrator;

    // Статические свойства для привязки в XAML ({x:Static ...}).
    public static Visibility SearchPanelVisibility => CanSearchAndFilter ? Visibility.Visible : Visibility.Collapsed;

    public static Visibility OrdersButtonVisibility => CanViewOrders ? Visibility.Visible : Visibility.Collapsed;

    public static Visibility AdminOnlyVisibility => CanEdit ? Visibility.Visible : Visibility.Collapsed;

    public static void SignIn(User user)
    {
        CurrentUser = user;
        Role = user.RoleName switch
        {
            "Администратор" => UserRole.Administrator,
            "Менеджер" => UserRole.Manager,
            _ => UserRole.Client
        };
    }

    public static void SignInAsGuest()
    {
        CurrentUser = null;
        Role = UserRole.Guest;
    }

    public static void SignOut() => SignInAsGuest();
}
