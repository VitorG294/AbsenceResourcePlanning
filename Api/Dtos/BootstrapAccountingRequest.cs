namespace Api.Dtos;

public class BootstrapAccountingRequest
{
    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public DateOnly EmploymentStartDate { get; set; }

    public bool IsHourlyPaid { get; set; }

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}