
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
            Username = $"test.{Guid.NewGuid():N}",
            Password = "EmployeePassword2026!",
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
    public async Task ApproveHolidayRequest_AllocatesAcrossEligiblePeriods()
    {
        var employee = await CreateEmployee();

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<AbsenceResourcePlanningDataConnection>();

            await db.InsertAsync(new HolidayAccount
            {
                EmployeeId = employee.EmployeeId,
                AccountType = HolidayAccountType.Weeks1To5,
                Balance = 20m,
                EarningPeriodStart = new DateOnly(2025, 9, 1),
                EarningPeriodEnd = new DateOnly(2026, 8, 31),
                UsagePeriodStart = new DateOnly(2025, 9, 1),
                UsagePeriodEnd = new DateOnly(2027, 12, 31)
            });
            await db.InsertAsync(new HolidayAccount
            {
                EmployeeId = employee.EmployeeId,
                AccountType = HolidayAccountType.Weeks1To5,
                Balance = 17m,
                EarningPeriodStart = new DateOnly(2026, 9, 1),
                EarningPeriodEnd = new DateOnly(2027, 8, 31),
                UsagePeriodStart = new DateOnly(2026, 9, 1),
                UsagePeriodEnd = new DateOnly(2028, 12, 31)
            });

            foreach (var dayOfWeek in new[]
                     {
                         DayOfWeek.Monday,
                         DayOfWeek.Tuesday,
                         DayOfWeek.Wednesday,
                         DayOfWeek.Thursday,
                         DayOfWeek.Friday
                     })
            {
                await db.InsertAsync(new EmployeeWorkSchedule
                {
                    EmployeeId = employee.EmployeeId,
                    DayOfWeek = dayOfWeek,
                    WorkingHours = 7.4m,
                    EffectiveFrom = new DateOnly(2026, 1, 1)
                });
            }
        }

        SetAuthorization("Employee", employee.EmployeeId);
        var holidayRequest = await CreateHolidayRequest(employee.EmployeeId);
        var reviewer = await CreateEmployee();

        SetAuthorization("Accounting", reviewer.EmployeeId);
        var reviewResponse = await _client.PutAsJsonAsync(
            $"/api/holidayrequests/{holidayRequest.HolidayRequestId}/approve",
            new ReviewHolidayRequest
            {
                ReviewedByEmployeeId = reviewer.EmployeeId,
                DecisionComment = "Approved across earning periods."
            });

        Assert.Equal(HttpStatusCode.NoContent, reviewResponse.StatusCode);

        using var resultScope = _factory.Services.CreateScope();
        var resultDb = resultScope.ServiceProvider
            .GetRequiredService<AbsenceResourcePlanningDataConnection>();
        var accounts = resultDb.HolidayAccounts
            .Where(a => a.EmployeeId == employee.EmployeeId)
            .OrderBy(a => a.EarningPeriodStart)
            .ToList();

        Assert.Equal(2, accounts.Count);
        Assert.Equal(0m, accounts[0].Balance);
        Assert.Equal(0m, accounts[1].Balance);
        Assert.Equal(20m, accounts[0].TakenInCurrentPeriod);
        Assert.Equal(17m, accounts[1].TakenInCurrentPeriod);

        var holidayTransactions = resultDb.HolidayAccountTransactions
            .Where(t =>
                accounts.Select(a => a.HolidayAccountId)
                    .Contains(t.HolidayAccountId) &&
                t.TransactionType == HolidayTransactionType.HolidayTaken)
            .ToList();
        Assert.Equal(-37m, holidayTransactions.Sum(t => t.Amount));
    }

    [Fact]
    public async Task MarkPayoutPaid_IsIdempotent()
    {
        var employee = await CreateEmployee();
        Guid accountId;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<AbsenceResourcePlanningDataConnection>();
            var account = new HolidayAccount
            {
                EmployeeId = employee.EmployeeId,
                AccountType = HolidayAccountType.Weeks1To5,
                Balance = 50m,
                EarningPeriodStart = new DateOnly(2025, 9, 1),
                EarningPeriodEnd = new DateOnly(2026, 8, 31),
                UsagePeriodStart = new DateOnly(2025, 9, 1),
                UsagePeriodEnd = new DateOnly(2027, 12, 31)
            };
            await db.InsertAsync(account);
            accountId = account.HolidayAccountId;
            await db.InsertAsync(new SalaryHistory
            {
                EmployeeId = employee.EmployeeId,
                EffectiveFrom = new DateOnly(2026, 1, 1),
                HolidayQualifyingSalary = 3000m,
                MonthlySalary = 3000m
            });
        }

        SetAuthorization("Accounting", Guid.NewGuid());
        var payoutResponse = await _client.PostAsJsonAsync(
            "/api/holiday-payouts",
            new HolidayPayoutRequest
            {
                EmployeeId = employee.EmployeeId,
                HolidayAccountId = accountId,
                AccountType = HolidayAccountType.Weeks1To5,
                Trigger = HolidayPayoutTrigger.ManualAccountingAdjustment,
                TriggerDate = new DateOnly(2026, 8, 31)
            });
        Assert.Equal(HttpStatusCode.Created, payoutResponse.StatusCode);

        var payout = await payoutResponse.Content
            .ReadFromJsonAsync<HolidayPayout>();
        Assert.NotNull(payout);

        var firstPayment = await _client.PutAsync(
            $"/api/holiday-payouts/{payout.HolidayPayoutId}/pay",
            null);
        var repeatedPayment = await _client.PutAsync(
            $"/api/holiday-payouts/{payout.HolidayPayoutId}/pay",
            null);

        Assert.Equal(HttpStatusCode.NoContent, firstPayment.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, repeatedPayment.StatusCode);

        using var resultScope = _factory.Services.CreateScope();
        var resultDb = resultScope.ServiceProvider
            .GetRequiredService<AbsenceResourcePlanningDataConnection>();
        var updatedAccount = resultDb.HolidayAccounts
            .First(a => a.HolidayAccountId == accountId);
        var payoutTransactions = resultDb.HolidayAccountTransactions
            .Where(t =>
                t.HolidayAccountId == accountId &&
                t.TransactionType == HolidayTransactionType.Payout)
            .ToList();

        Assert.Equal(0m, updatedAccount.Balance);
        Assert.Single(payoutTransactions);
        Assert.Equal(-50m, payoutTransactions[0].Amount);
    }

    [Fact]
    public async Task GetEmployeeLiability_ReportsMissingSalaryHistory()
    {
        var employee = await CreateEmployee();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var periodStart = today.AddDays(-30);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<AbsenceResourcePlanningDataConnection>();
            var employeeRecord = db.Employees
                .First(e => e.EmployeeId == employee.EmployeeId);
            employeeRecord.EmploymentStartDate = periodStart;
            await db.UpdateAsync(employeeRecord);
            await db.InsertAsync(new HolidayAccount
            {
                EmployeeId = employee.EmployeeId,
                AccountType = HolidayAccountType.Weeks1To5,
                Balance = 10m,
                EarningPeriodStart = periodStart,
                EarningPeriodEnd = today,
                UsagePeriodStart = periodStart,
                UsagePeriodEnd = today
            });
        }

        SetAuthorization("Accounting", employee.EmployeeId);
        var response = await _client.GetAsync(
            $"/api/holiday-administration/liability/{employee.EmployeeId}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var message = await response.Content.ReadAsStringAsync();
        Assert.Contains(periodStart.ToString("yyyy-MM-dd"), message);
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

    [Fact]
    public async Task RunMonthlyAccrual_IsIdempotentForSameMonth()
    {
        var employee = await CreateEmployee();

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<AbsenceResourcePlanningDataConnection>();

            foreach (var dayOfWeek in new[]
                     {
                         DayOfWeek.Monday,
                         DayOfWeek.Tuesday,
                         DayOfWeek.Wednesday,
                         DayOfWeek.Thursday,
                         DayOfWeek.Friday
                     })
            {
                await db.InsertAsync(new EmployeeWorkSchedule
                {
                    EmployeeId = employee.EmployeeId,
                    DayOfWeek = dayOfWeek,
                    WorkingHours = dayOfWeek == DayOfWeek.Friday ? 7m : 7.5m,
                    EffectiveFrom = new DateOnly(2026, 1, 1)
                });
            }
        }

        SetAuthorization("Accounting", employee.EmployeeId);

        var path =
            $"/api/holiday-administration/accrual/{employee.EmployeeId}?month=2026-03-01";
        var firstResponse = await _client.PostAsync(path, null);
        var secondResponse = await _client.PostAsync(path, null);

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);

        using var resultScope = _factory.Services.CreateScope();
        var resultDb = resultScope.ServiceProvider
            .GetRequiredService<AbsenceResourcePlanningDataConnection>();
        var accounts = resultDb.HolidayAccounts
            .Where(a => a.EmployeeId == employee.EmployeeId)
            .ToList();
        var transactions = resultDb.HolidayAccountTransactions
            .Where(t =>
                accounts.Select(a => a.HolidayAccountId)
                    .Contains(t.HolidayAccountId) &&
                t.TransactionType == HolidayTransactionType.Accrual &&
                t.TransactionDate == new DateOnly(2026, 3, 31))
            .ToList();

        Assert.Equal(2, transactions.Count);
        Assert.All(accounts, account => Assert.True(account.Balance > 0));

        var septemberResponse = await _client.PostAsync(
            $"/api/holiday-administration/accrual/{employee.EmployeeId}?month=2026-09-01",
            null);
        Assert.Equal(HttpStatusCode.OK, septemberResponse.StatusCode);

        var septemberAccounts = resultDb.HolidayAccounts
            .Where(a => a.EmployeeId == employee.EmployeeId)
            .ToList();
        Assert.Contains(septemberAccounts, account =>
            account.AccountType == HolidayAccountType.Weeks1To5 &&
            account.EarningPeriodStart == new DateOnly(2026, 9, 1) &&
            account.UsagePeriodEnd == new DateOnly(2027, 12, 31));
        Assert.Contains(septemberAccounts, account =>
            account.AccountType == HolidayAccountType.Week6 &&
            account.EarningPeriodStart == new DateOnly(2026, 1, 1));
    }

    [Fact]
    public async Task ApplyRulePreset_SavesParametersAtTheEffectiveDate()
    {
        var effectiveFrom =
            DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);
        SetAuthorization("Accounting", Guid.NewGuid());

        var presetName = "Ferieloven (minimum)";
        var response = await _client.PostAsync(
            $"/api/rules/presets/{Uri.EscapeDataString(presetName)}/apply" +
            $"?effectiveFrom={effectiveFrom:yyyy-MM-dd}",
            null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider
            .GetRequiredService<AbsenceResourcePlanningDataConnection>();
        var week6Rule = db.HolidayRuleParameters.First(parameter =>
            parameter.Key == "week_6_enabled" &&
            parameter.EffectiveFrom == effectiveFrom);
        var presets = db.HolidayRulePresets.ToList();

        Assert.Equal(0m, week6Rule.DecimalValue);
        Assert.True(
            presets.Single(preset => preset.Name == presetName).IsActive,
            string.Join(
                ", ",
                presets.Select(preset =>
                    $"{preset.Name}={preset.IsActive}")));
        Assert.Single(presets, preset => preset.IsActive);
    }

    [Fact]
    public void DanishCalendar_DoesNotTreatStoreBededagAsPublicHolidayIn2026()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider
            .GetRequiredService<AbsenceResourcePlanningDataConnection>();

        var storeBededag2026 = new DateOnly(2026, 5, 1);
        var markedAsPublicHoliday = db.NonWorkingDays.Any(day =>
            day.Date == storeBededag2026 &&
            day.Name == "Store bededag");

        Assert.False(markedAsPublicHoliday);
    }
}
