namespace Infrastructure.Entities;

public class UserAccount
{
    public Guid UserAccountId { get; set; } = Guid.NewGuid();

    public Guid EmployeeId { get; set; }

    public string Username { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public string Role { get; set; } = "Employee";
}