
using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Xunit;

namespace UnitTests.Integration;

public class EmployeesIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public EmployeesIntegrationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetEmployees_ReturnsOk()
    {
        // Act
        var response = await _client.GetAsync("/api/employees");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CreateEmployee_ReturnsCreatedEmployee()
    {
        // Arrange
        var email = $"john.{Guid.NewGuid()}@example.com";

        var request = new CreateEmployeeRequest
        {
            FirstName = "John",
            LastName = "Smith",
            Email = email,
            EmploymentStartDate = new DateOnly(2026, 1, 1),
            IsHourlyPaid = false
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/employees", request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var employee = await response.Content.ReadFromJsonAsync<EmployeeResponse>();

        Assert.NotNull(employee);
        Assert.Equal("John", employee.FirstName);
        Assert.Equal("Smith", employee.LastName);
        Assert.Equal(email, employee.Email);
    }

    [Fact]
    public async Task GetEmployee_ReturnsCreatedEmployee()
    {
        // Arrange
        var email = $"jane.{Guid.NewGuid()}@example.com";

        var request = new CreateEmployeeRequest
        {
            FirstName = "Jane",
            LastName = "Doe",
            Email = email,
            EmploymentStartDate = new DateOnly(2026, 1, 1),
            IsHourlyPaid = true
        };

        var createResponse = await _client.PostAsJsonAsync("/api/employees", request);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var createdEmployee =
            await createResponse.Content.ReadFromJsonAsync<EmployeeResponse>();

        Assert.NotNull(createdEmployee);

        // Act
        var response = await _client.GetAsync(
            $"/api/employees/{createdEmployee.EmployeeId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var employee = await response.Content.ReadFromJsonAsync<EmployeeResponse>();

        Assert.NotNull(employee);
        Assert.Equal(createdEmployee.EmployeeId, employee.EmployeeId);
        Assert.Equal("Jane", employee.FirstName);
    }

    [Fact]
    public async Task CreateEmployee_WithDuplicateEmail_ReturnsConflict()
    {
        // Arrange
        var email = $"duplicate.{Guid.NewGuid()}@example.com";

        var request = new CreateEmployeeRequest
        {
            FirstName = "John",
            LastName = "Smith",
            Email = email,
            EmploymentStartDate = new DateOnly(2026, 1, 1),
            IsHourlyPaid = false
        };

        var firstResponse = await _client.PostAsJsonAsync("/api/employees", request);

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

        // Act
        var response = await _client.PostAsJsonAsync("/api/employees", request);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}
