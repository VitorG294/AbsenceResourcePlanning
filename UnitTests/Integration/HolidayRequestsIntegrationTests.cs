
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using Api.Dtos;
using Infrastructure.Data;
using Infrastructure.Entities;
using LinqToDB;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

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

    private void SetAuthorization(string role, Guid employeeId)
    {
        var jwtOptions = _factory.Services
            .GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
            .Get(JwtBearerDefaults.AuthenticationScheme);

        var validationParameters =
            jwtOptions.TokenValidationParameters;

        var signingKey = validationParameters.IssuerSigningKey
            ?? throw new InvalidOperationException(
                "The API JWT signing key is not configured.");

        var issuer = validationParameters.ValidIssuer
            ?? throw new InvalidOperationException(
                "The API JWT issuer is not configured.");

        var audience = validationParameters.ValidAudience
            ?? throw new InvalidOperationException(
                "The API JWT audience is not configured.");

        var credentials = new SigningCredentials(
            signingKey,
            SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new(ClaimTypes.Name, "integration-test"),
            new(ClaimTypes.Role, role),
            new("EmployeeId", employeeId.ToString())
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: credentials);

        var tokenString =
            new JwtSecurityTokenHandler().WriteToken(token);

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokenString);
    }

    private async Task<EmployeeResponse> CreateEmployee()
    {
        // Employee creation requires Accounting authorization.
        SetAuthorization("Accounting", Guid.NewGuid());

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

        var db = scope.ServiceProvider
            .GetRequiredService<AbsenceResourcePlanningDataConnection>();

        await db.InsertAsync(new HolidayAccount
        {
            EmployeeId = employeeId,
            AccountType = HolidayAccountType.Weeks1To5,
            Balance = 25,
            EarningPeriodStart = new DateOnly(2026, 1, 1),
            EarningPeriodEnd = new DateOnly(2027, 12, 31),
            UsagePeriodStart = new DateOnly(2026, 1, 1),
            UsagePeriodEnd = new DateOnly(2028, 12, 31)
        });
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
        SetAuthorization("Accounting", Guid.NewGuid());

        var response = await _client.GetAsync("/api/holidayrequests");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CreateHolidayRequest_ReturnsCreatedRequest()
    {
        var employee = await CreateEmployee();

        await CreateHolidayAccount(employee.EmployeeId);

        SetAuthorization("Employee", employee.EmployeeId);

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

        SetAuthorization("Employee", employee.EmployeeId);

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

        // The employee submits their own request.
        SetAuthorization("Employee", employee.EmployeeId);

        var createdRequest =
            await CreateHolidayRequest(employee.EmployeeId);

        // Accounting reviews the request.
        SetAuthorization("Accounting", reviewer.EmployeeId);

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

        SetAuthorization("Employee", employee.EmployeeId);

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

        SetAuthorization("Employee", employee.EmployeeId);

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

        SetAuthorization("Employee", employee.EmployeeId);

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
