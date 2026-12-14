
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using Api.Dtos;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace UnitTests.Integration;

public class EmployeesIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public EmployeesIntegrationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();

        var jwtOptions = factory.Services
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

        var token = CreateAccountingToken(
            signingKey,
            issuer,
            audience);

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
    }

    private static string CreateAccountingToken(
        SecurityKey signingKey,
        string issuer,
        string audience)
    {
        var credentials = new SigningCredentials(
            signingKey,
            SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new(ClaimTypes.Name, "accounting-test"),
            new(ClaimTypes.Role, "Accounting"),
            new("EmployeeId", Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static async Task AssertStatusCodeAsync(
        HttpResponseMessage response,
        HttpStatusCode expectedStatusCode)
    {
        var responseBody = await response.Content.ReadAsStringAsync();

        Assert.True(
            response.StatusCode == expectedStatusCode,
            $"Expected status code: {expectedStatusCode}\n" +
            $"Actual status code: {response.StatusCode}\n" +
            $"Response body: {responseBody}");
    }

    [Fact]
    public async Task GetEmployees_ReturnsOk()
    {
        var response = await _client.GetAsync("/api/employees");

        await AssertStatusCodeAsync(response, HttpStatusCode.OK);
    }

    [Fact]
    public async Task CreateEmployee_ReturnsCreatedEmployee()
    {
        var email = $"john.{Guid.NewGuid()}@example.com";

        var request = new CreateEmployeeRequest
        {
            FirstName = "John",
            LastName = "Smith",
            Email = email,
            Username = $"john.{Guid.NewGuid():N}",
            Password = "EmployeePassword2026!",
            EmploymentStartDate = new DateOnly(2026, 1, 1),
            IsHourlyPaid = false
        };

        var response = await _client.PostAsJsonAsync(
            "/api/employees",
            request);

        await AssertStatusCodeAsync(response, HttpStatusCode.Created);

        var employee =
            await response.Content.ReadFromJsonAsync<EmployeeResponse>();

        Assert.NotNull(employee);
        Assert.Equal("John", employee.FirstName);
        Assert.Equal("Smith", employee.LastName);
        Assert.Equal(email, employee.Email);
    }

    [Fact]
    public async Task CreateEmployee_WithCredentials_AllowsEmployeeLogin()
    {
        var username = $"employee.{Guid.NewGuid():N}";
        var request = new CreateEmployeeRequest
        {
            FirstName = "Employee",
            LastName = "Login",
            Email = $"{username}@example.com",
            Username = username,
            Password = "EmployeePassword2026!",
            EmploymentStartDate = new DateOnly(2026, 1, 1)
        };

        var createResponse = await _client.PostAsJsonAsync(
            "/api/employees",
            request);

        await AssertStatusCodeAsync(createResponse, HttpStatusCode.Created);

        var employee =
            await createResponse.Content.ReadFromJsonAsync<EmployeeResponse>();
        Assert.NotNull(employee);

        var loginResponse = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                username,
                password = request.Password
            });

        await AssertStatusCodeAsync(loginResponse, HttpStatusCode.OK);

        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);
        Assert.Equal(employee.EmployeeId, login.EmployeeId);
        Assert.Equal("Employee", login.Role);
    }

    [Fact]
    public async Task CreateEmployee_WithOnlyOneCredential_ReturnsBadRequest()
    {
        var request = new CreateEmployeeRequest
        {
            FirstName = "Employee",
            LastName = "Incomplete",
            Email = $"incomplete.{Guid.NewGuid():N}@example.com",
            Username = $"employee.{Guid.NewGuid():N}",
            EmploymentStartDate = new DateOnly(2026, 1, 1)
        };

        var response = await _client.PostAsJsonAsync(
            "/api/employees",
            request);

        await AssertStatusCodeAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetEmployee_ReturnsCreatedEmployee()
    {
        var email = $"jane.{Guid.NewGuid()}@example.com";

        var request = new CreateEmployeeRequest
        {
            FirstName = "Jane",
            LastName = "Doe",
            Email = email,
            Username = $"jane.{Guid.NewGuid():N}",
            Password = "EmployeePassword2026!",
            EmploymentStartDate = new DateOnly(2026, 1, 1),
            IsHourlyPaid = true
        };

        var createResponse =
            await _client.PostAsJsonAsync("/api/employees", request);

        await AssertStatusCodeAsync(
            createResponse,
            HttpStatusCode.Created);

        var createdEmployee =
            await createResponse.Content.ReadFromJsonAsync<EmployeeResponse>();

        Assert.NotNull(createdEmployee);

        var response = await _client.GetAsync(
            $"/api/employees/{createdEmployee.EmployeeId}");

        await AssertStatusCodeAsync(response, HttpStatusCode.OK);

        var employee =
            await response.Content.ReadFromJsonAsync<EmployeeResponse>();

        Assert.NotNull(employee);
        Assert.Equal(createdEmployee.EmployeeId, employee.EmployeeId);
        Assert.Equal("Jane", employee.FirstName);
    }

    [Fact]
    public async Task CreateEmployee_WithDuplicateEmail_ReturnsConflict()
    {
        var email = $"duplicate.{Guid.NewGuid()}@example.com";

        var request = new CreateEmployeeRequest
        {
            FirstName = "John",
            LastName = "Smith",
            Email = email,
            Username = $"duplicate.{Guid.NewGuid():N}",
            Password = "EmployeePassword2026!",
            EmploymentStartDate = new DateOnly(2026, 1, 1),
            IsHourlyPaid = false
        };

        var firstResponse =
            await _client.PostAsJsonAsync("/api/employees", request);

        await AssertStatusCodeAsync(
            firstResponse,
            HttpStatusCode.Created);

        var response =
            await _client.PostAsJsonAsync("/api/employees", request);

        await AssertStatusCodeAsync(
            response,
            HttpStatusCode.Conflict);
    }
}
