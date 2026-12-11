namespace BikeShop.Models;

public class User
{
    public int UserId { get; set; }

    public string Surname { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string? Patronymic { get; set; }

    public string RoleName { get; set; } = string.Empty;

    public string FullName =>
        string.Join(" ", new[] { Surname, FirstName, Patronymic }.Where(part => !string.IsNullOrWhiteSpace(part)));
}
