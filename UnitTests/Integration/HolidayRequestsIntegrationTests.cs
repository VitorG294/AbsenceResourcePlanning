
using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Infrastructure.Data;
using Infrastructure.Entities;
using Microsoft.Extensions.DependencyInjection;

namespace UnitTests.Integration;

public class HolidayRequestsIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public HolidayRequestsIntegrationTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private async Task<EmployeeResponse> CreateEmployee()
    {
        var request = new CreateEmployeeRequest
        {
            FirstName = "Test",
            LastName = "Employee",
            Email = $"test.{Guid.NewGuid()}@example.com",
            EmploymentStartDate = new DateOnly(2026, 1, 1),
            IsHourlyPaid = false
        };

        var response = await _client.PostAsJsonAsync(
            "/api/employees", request);

        response.EnsureSuccessStatusCode();

        var employee =
            await response.Content.ReadFromJsonAsync<EmployeeResponse>();

        Assert.NotNull(employee);

        return employee;
    }

    private async Task CreateHolidayAccount(Guid employeeId)
    {
        using var scope = _factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<AbsenceResourcePlanningDbContext>();

        dbContext.HolidayAccounts.Add(new HolidayAccount
        {
            EmployeeId = employeeId,
            AccountType = HolidayAccountType.Weeks1To5,
            Balance = 25,
            EarningPeriodStart = new DateOnly(2026, 1, 1),
            EarningPeriodEnd = new DateOnly(2027, 12, 31),
            UsagePeriodStart = new DateOnly(2026, 1, 1),
            UsagePeriodEnd = new DateOnly(2028, 12, 31)
        });

        await dbContext.SaveChangesAsync();
    }

    private async Task<HolidayRequestResponse> CreateHolidayRequest(
        Guid employeeId)
    {
        var request = new CreateHolidayRequest
        {
            EmployeeId = employeeId,
            AccountType = HolidayAccountType.Weeks1To5,
            StartDate = new DateOnly(2027, 2, 1),
            EndDate = new DateOnly(2027, 2, 5)
        };

        var response = await _client.PostAsJsonAsync(
            "/api/holidayrequests", request);

        response.EnsureSuccessStatusCode();

        var holidayRequest =
            await response.Content.ReadFromJsonAsync<HolidayRequestResponse>();

        Assert.NotNull(holidayRequest);

        return holidayRequest;
    }

    [Fact]
    public async Task GetHolidayRequests_ReturnsOk()
    {
        var response = await _client.GetAsync("/api/holidayrequests");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CreateHolidayRequest_ReturnsCreatedRequest()
    {
        var employee = await CreateEmployee();
        await CreateHolidayAccount(employee.EmployeeId);

        var request = new CreateHolidayRequest
        {
            EmployeeId = employee.EmployeeId,
            AccountType = HolidayAccountType.Weeks1To5,
            StartDate = new DateOnly(2027, 2, 1),
            EndDate = new DateOnly(2027, 2, 5)
        };

        var response = await _client.PostAsJsonAsync(
            "/api/holidayrequests", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var createdRequest =
            await response.Content.ReadFromJsonAsync<HolidayRequestResponse>();

        Assert.NotNull(createdRequest);
        Assert.Equal(employee.EmployeeId, createdRequest.EmployeeId);
        Assert.Equal(HolidayRequestStatus.Pending, createdRequest.Status);
    }

    [Fact]
    public async Task GetHolidayRequest_ReturnsCreatedRequest()
    {
        var employee = await CreateEmployee();
        await CreateHolidayAccount(employee.EmployeeId);

        var createdRequest =
            await CreateHolidayRequest(employee.EmployeeId);

        var response = await _client.GetAsync(
            $"/api/holidayrequests/{createdRequest.HolidayRequestId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var request =
            await response.Content.ReadFromJsonAsync<HolidayRequestResponse>();

        Assert.NotNull(request);
        Assert.Equal(
            createdRequest.HolidayRequestId,
            request.HolidayRequestId);
    }

    [Fact]
    public async Task RejectHolidayRequest_ChangesStatusToRejected()
    {
        var employee = await CreateEmployee();
        await CreateHolidayAccount(employee.EmployeeId);

        var reviewer = await CreateEmployee();

        var createdRequest =
            await CreateHolidayRequest(employee.EmployeeId);

        var review = new ReviewHolidayRequest
        {
            ReviewedByEmployeeId = reviewer.EmployeeId,
            DecisionComment = "Integration test rejection."
        };

        var response = await _client.PutAsJsonAsync(
            $"/api/holidayrequests/{createdRequest.HolidayRequestId}/reject",
            review);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var getResponse = await _client.GetAsync(
            $"/api/holidayrequests/{createdRequest.HolidayRequestId}");

        var updatedRequest =
            await getResponse.Content.ReadFromJsonAsync<HolidayRequestResponse>();

        Assert.NotNull(updatedRequest);
        Assert.Equal(HolidayRequestStatus.Rejected, updatedRequest.Status);
        Assert.Equal(
            reviewer.EmployeeId,
            updatedRequest.ReviewedByEmployeeId);
    }

    [Fact]
    public async Task CancelHolidayRequest_ChangesStatusToCancelled()
    {
        var employee = await CreateEmployee();
        await CreateHolidayAccount(employee.EmployeeId);

        var createdRequest =
            await CreateHolidayRequest(employee.EmployeeId);

        var response = await _client.PutAsync(
            $"/api/holidayrequests/{createdRequest.HolidayRequestId}/cancel",
            null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var getResponse = await _client.GetAsync(
            $"/api/holidayrequests/{createdRequest.HolidayRequestId}");

        var updatedRequest =
            await getResponse.Content.ReadFromJsonAsync<HolidayRequestResponse>();

        Assert.NotNull(updatedRequest);
        Assert.Equal(HolidayRequestStatus.Cancelled, updatedRequest.Status);
        Assert.Equal(
            "Cancelled by employee.",
            updatedRequest.DecisionComment);
    }

    [Fact]
    public async Task CreateHolidayRequest_WithOverlappingDates_ReturnsConflict()
    {
        var employee = await CreateEmployee();
        await CreateHolidayAccount(employee.EmployeeId);

        await CreateHolidayRequest(employee.EmployeeId);

        var overlappingRequest = new CreateHolidayRequest
        {
            EmployeeId = employee.EmployeeId,
            AccountType = HolidayAccountType.Weeks1To5,
            StartDate = new DateOnly(2027, 2, 3),
            EndDate = new DateOnly(2027, 2, 7)
        };

        var response = await _client.PostAsJsonAsync(
            "/api/holidayrequests", overlappingRequest);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CreateHolidayRequest_WithInvalidDateRange_ReturnsBadRequest()
    {
        var employee = await CreateEmployee();
        await CreateHolidayAccount(employee.EmployeeId);

        var request = new CreateHolidayRequest
        {
            EmployeeId = employee.EmployeeId,
            AccountType = HolidayAccountType.Weeks1To5,
            StartDate = new DateOnly(2027, 2, 10),
            EndDate = new DateOnly(2027, 2, 1)
        };

        var response = await _client.PostAsJsonAsync(
            "/api/holidayrequests", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
