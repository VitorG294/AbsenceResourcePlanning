using Infrastructure.Data;
using Infrastructure.Entities;
using LinqToDB;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Service;

namespace Api.Controllers;

[ApiController]
[Route("api/holiday-administration")]
[Authorize(Policy = "Accounting")]
public class HolidayAdministrationController : ControllerBase
{
    private readonly AbsenceResourcePlanningDataConnection _db;

    public HolidayAdministrationController(
        AbsenceResourcePlanningDataConnection db)
    {
        _db = db;
    }

    [HttpPost("accrual/{employeeId:guid}")]
    public async Task<ActionResult<object>> RunMonthlyAccrual(
        Guid employeeId,
        [FromQuery] DateOnly month)
    {
        var employee = _db.Employees
            .FirstOrDefault(e => e.EmployeeId == employeeId);

        if (employee == null)
        {
            return NotFound("The employee does not exist.");
        }

        var monthStart = new DateOnly(month.Year, month.Month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);

        var firstEmploymentDay = employee.EmploymentStartDate > monthStart
            ? employee.EmploymentStartDate
            : monthStart;
        var lastEmploymentDay = employee.EmploymentEndDate.HasValue &&
                                employee.EmploymentEndDate.Value < monthEnd
            ? employee.EmploymentEndDate.Value
            : monthEnd;

        if (firstEmploymentDay > lastEmploymentDay)
        {
            return BadRequest("The employee was not employed in this month.");
        }

        var employedCalendarDays =
            lastEmploymentDay.DayNumber - firstEmploymentDay.DayNumber + 1;
        var fraction = (decimal)employedCalendarDays /
                       DateTime.DaysInMonth(month.Year, month.Month);

        var schedules = _db.EmployeeWorkSchedules
            .Where(s =>
                s.EmployeeId == employeeId &&
                s.EffectiveFrom <= monthEnd &&
                (s.EffectiveUntil == null ||
                 s.EffectiveUntil >= monthStart))
            .ToList();

        var scheduledHoursPerWeek = schedules
            .Where(s =>
                s.EffectiveFrom <= monthEnd &&
                (s.EffectiveUntil == null ||
                 s.EffectiveUntil >= monthStart))
            .GroupBy(s => s.DayOfWeek)
            .Sum(g => g
                .OrderByDescending(s => s.EffectiveFrom)
                .First().WorkingHours);

        var fullTimeHours = GetParameter(
            "full_time_hours_per_week",
            monthStart,
            37m);

        var daysPerMonth = GetParameter(
            "weeks_1_5_days_per_month",
            monthStart,
            2.08m);

        var week6Enabled = GetParameter(
            "week_6_enabled",
            monthStart,
            1m);

        var week6PerMonth = GetParameter(
            "week_6_hours_per_month",
            monthStart,
            3.083m);

        var accountsCreated = 0;

        var period1 = HolidayAccountPeriodCalculator.ForMonth(
            HolidayAccountType.Weeks1To5,
            monthStart);
        var account1 = _db.HolidayAccounts
            .FirstOrDefault(a =>
                a.EmployeeId == employeeId &&
                a.AccountType == HolidayAccountType.Weeks1To5 &&
                a.EarningPeriodStart == period1.EarningPeriodStart);

        if (account1 == null)
        {
            account1 = new HolidayAccount
            {
                EmployeeId = employeeId,
                AccountType = HolidayAccountType.Weeks1To5,
                EarningPeriodStart = period1.EarningPeriodStart,
                EarningPeriodEnd = period1.EarningPeriodEnd,
                UsagePeriodStart = period1.UsagePeriodStart,
                UsagePeriodEnd = period1.UsagePeriodEnd,
                Balance = 0
            };
            await _db.InsertAsync(account1);
            accountsCreated++;
        }

        var description1 = $"Monthly accrual for {monthStart:yyyy-MM}.";
        var alreadyAccrued1 = _db.HolidayAccountTransactions.Any(t =>
            t.HolidayAccountId == account1.HolidayAccountId &&
            t.TransactionType == HolidayTransactionType.Accrual &&
            t.Description == description1);
        var accrual1 = alreadyAccrued1
            ? 0m
            : HolidayAdministrationCalculator.CalculateWeeks1To5AccrualHours(
                daysPerMonth,
                scheduledHoursPerWeek,
                fullTimeHours,
                fraction);

        if (!alreadyAccrued1)
        {
            account1.Balance += accrual1;
            account1.EarnedInCurrentPeriod += accrual1;
            await _db.UpdateAsync(account1);
            await _db.InsertAsync(new HolidayAccountTransaction
            {
                HolidayAccountId = account1.HolidayAccountId,
                TransactionType = HolidayTransactionType.Accrual,
                Amount = accrual1,
                TransactionDate = monthEnd,
                Description = description1
            });
        }

        decimal week6Accrued = 0;
        if (week6Enabled >= 1m)
        {
            var period6 = HolidayAccountPeriodCalculator.ForMonth(
                HolidayAccountType.Week6,
                monthStart);
            var account6 = _db.HolidayAccounts
                .FirstOrDefault(a =>
                    a.EmployeeId == employeeId &&
                    a.AccountType == HolidayAccountType.Week6 &&
                    a.EarningPeriodStart == period6.EarningPeriodStart);

            if (account6 == null)
            {
                account6 = new HolidayAccount
                {
                    EmployeeId = employeeId,
                    AccountType = HolidayAccountType.Week6,
                    EarningPeriodStart = period6.EarningPeriodStart,
                    EarningPeriodEnd = period6.EarningPeriodEnd,
                    UsagePeriodStart = period6.UsagePeriodStart,
                    UsagePeriodEnd = period6.UsagePeriodEnd,
                    Balance = 0
                };
                await _db.InsertAsync(account6);
                accountsCreated++;
            }

            var description6 =
                $"Monthly sixth-week accrual for {monthStart:yyyy-MM}.";
            var alreadyAccrued6 = _db.HolidayAccountTransactions.Any(t =>
                t.HolidayAccountId == account6.HolidayAccountId &&
                t.TransactionType == HolidayTransactionType.Accrual &&
                t.Description == description6);
            week6Accrued = alreadyAccrued6
                ? 0m
                : HolidayAdministrationCalculator.CalculateWeek6AccrualHours(
                    week6PerMonth,
                    scheduledHoursPerWeek,
                    fullTimeHours,
                    fraction);

            if (!alreadyAccrued6)
            {
                account6.Balance += week6Accrued;
                account6.EarnedInCurrentPeriod += week6Accrued;
                await _db.UpdateAsync(account6);
                await _db.InsertAsync(new HolidayAccountTransaction
                {
                    HolidayAccountId = account6.HolidayAccountId,
                    TransactionType = HolidayTransactionType.Accrual,
                    Amount = week6Accrued,
                    TransactionDate = monthEnd,
                    Description = description6
                });
            }
        }

        return Ok(new
        {
            employeeId,
            month = monthStart.ToString("yyyy-MM"),
            scheduledHoursPerWeek,
            weeks1To5AccruedHours = accrual1,
            week6AccruedHours = week6Accrued,
            accountsCreated
        });
    }

    [HttpGet("liability/{employeeId:guid}")]
    public ActionResult<object> GetEmployeeLiability(Guid employeeId)
    {
        var employee = _db.Employees
            .FirstOrDefault(e => e.EmployeeId == employeeId);

        if (employee == null)
        {
            return NotFound("The employee does not exist.");
        }

        var accounts = _db.HolidayAccounts
            .Where(a => a.EmployeeId == employeeId)
            .ToList();

        var asOf = DateOnly.FromDateTime(DateTime.UtcNow);
        var calculations = new List<(
            HolidayAccount Account,
            decimal Salary,
            decimal Percentage,
            decimal Supplement,
            decimal Liability,
            DateOnly? MissingSalaryDate)>();
        foreach (var account in accounts)
        {
            var calculation = CalculateAccountLiability(
                employeeId,
                account,
                asOf);
            calculations.Add((
                account,
                calculation.Salary,
                calculation.Percentage,
                calculation.Supplement,
                calculation.Liability,
                calculation.MissingSalaryDate));
        }

        var missingCoverage = calculations.FirstOrDefault(c =>
            c.MissingSalaryDate.HasValue);
        if (missingCoverage.MissingSalaryDate.HasValue)
        {
            return Conflict(
                $"Salary history for {missingCoverage.Account.EarningPeriodStart:yyyy-MM-dd} to {missingCoverage.Account.EarningPeriodEnd:yyyy-MM-dd} is missing on {missingCoverage.MissingSalaryDate:yyyy-MM-dd}.");
        }

        decimal total = 0;
        var details = new List<object>();
        foreach (var calculation in calculations)
        {
            var account = calculation.Account;
            account.LiabilityDkk = calculation.Liability;
            _db.Update(account);
            total += calculation.Liability;
            details.Add(new
            {
                account.HolidayAccountId,
                account.AccountType,
                balance = account.Balance,
                earningPeriodStart = account.EarningPeriodStart,
                earningPeriodEnd = account.EarningPeriodEnd,
                usagePeriodEnd = account.UsagePeriodEnd,
                salary = calculation.Salary,
                percentage = calculation.Percentage,
                supplement = calculation.Supplement,
                liabilityDkk = calculation.Liability
            });
        }

        return Ok(new
        {
            employeeId,
            employeeName = $"{employee.FirstName} {employee.LastName}",
            totalLiabilityDkk = Math.Round(total, 2),
            accounts = details
        });
    }

    [HttpGet("liability/company")]
    public ActionResult<object> GetCompanyLiability()
    {
        decimal total = 0;
        var employees = _db.Employees.ToList();
        var employeeValues = new List<object>();
        var calculations = new List<(
            Guid EmployeeId,
            string EmployeeName,
            HolidayAccount Account,
            decimal Liability,
            DateOnly? MissingSalaryDate)>();

        foreach (var employee in employees)
        {
            var accounts = _db.HolidayAccounts
                .Where(a => a.EmployeeId == employee.EmployeeId)
                .ToList();

            var asOf = DateOnly.FromDateTime(DateTime.UtcNow);
            foreach (var account in accounts)
            {
                var calculation = CalculateAccountLiability(
                    employee.EmployeeId,
                    account,
                    asOf);
                calculations.Add((
                    employee.EmployeeId,
                    $"{employee.FirstName} {employee.LastName}",
                    account,
                    calculation.Liability,
                    calculation.MissingSalaryDate));
            }
        }

        var missingCoverage = calculations
            .Where(c => c.MissingSalaryDate.HasValue)
            .Select(c => new
            {
                c.EmployeeId,
                c.EmployeeName,
                c.Account.HolidayAccountId,
                c.MissingSalaryDate
            })
            .ToList();
        if (missingCoverage.Count > 0)
        {
            return Conflict(new
            {
                Message = "Salary history coverage is incomplete for one or more accounts.",
                missingSalaryCoverage = missingCoverage
            });
        }

        foreach (var employee in employees)
        {
            var employeeCalculations = calculations
                .Where(c => c.EmployeeId == employee.EmployeeId)
                .ToList();
            var employeeTotal = employeeCalculations.Sum(c => c.Liability);
            foreach (var calculation in employeeCalculations)
            {
                calculation.Account.LiabilityDkk = calculation.Liability;
                _db.Update(calculation.Account);
            }

            total += employeeTotal;
            employeeValues.Add(new
            {
                employee.EmployeeId,
                employeeName = $"{employee.FirstName} {employee.LastName}",
                liabilityDkk = employeeTotal
            });
        }

        return Ok(new
        {
            totalLiabilityDkk = Math.Round(total, 2),
            employees = employeeValues
        });
    }

    private decimal GetParameter(
        string key,
        DateOnly date,
        decimal fallback)
    {
        return _db.HolidayRuleParameters
            .Where(p =>
                p.Key == key &&
                p.EffectiveFrom <= date)
            .OrderByDescending(p => p.EffectiveFrom)
            .Select(p => p.DecimalValue)
            .FirstOrDefault() ?? fallback;
    }

    private (
        decimal Salary,
        decimal Percentage,
        decimal Supplement,
        decimal Liability,
        DateOnly? MissingSalaryDate)
        CalculateAccountLiability(
            Guid employeeId,
            HolidayAccount account,
            DateOnly asOf)
    {
        var employee = _db.Employees
            .FirstOrDefault(e => e.EmployeeId == employeeId)
            ?? throw new InvalidOperationException(
                $"Employee {employeeId} was not found.");
        var periodStart = account.EarningPeriodStart >
                          employee.EmploymentStartDate
            ? account.EarningPeriodStart
            : employee.EmploymentStartDate;
        var periodEnd = account.EarningPeriodEnd < asOf
            ? account.EarningPeriodEnd
            : asOf;
        if (employee.EmploymentEndDate.HasValue &&
            employee.EmploymentEndDate.Value < periodEnd)
        {
            periodEnd = employee.EmploymentEndDate.Value;
        }

        var salaryHistory = _db.SalaryHistories
            .Where(s =>
                s.EmployeeId == employeeId &&
                s.EffectiveFrom <= periodEnd &&
                (s.EffectiveUntil == null ||
                 s.EffectiveUntil >= periodStart))
            .ToList();
        DateOnly? missingSalaryDate = null;
        var salary = 0m;
        if (periodStart <= periodEnd && account.Balance > 0)
        {
            missingSalaryDate = SalaryPeriodCalculator
                .FindFirstUncoveredDate(
                    salaryHistory,
                    periodStart,
                    periodEnd);
            if (!missingSalaryDate.HasValue)
            {
                salary = SalaryPeriodCalculator.CalculateQualifyingSalary(
                    salaryHistory,
                    periodStart,
                    periodEnd);
            }
        }
        var percentage = account.AccountType ==
            HolidayAccountType.Weeks1To5
            ? GetParameter(
                "weeks_1_5_payout_percent",
                account.EarningPeriodEnd,
                12.5m)
            : GetParameter(
                "week_6_payout_percent",
                account.EarningPeriodEnd,
                2.5m);
        var supplement = GetParameter(
                "holiday_supplement_base_percent",
                account.EarningPeriodEnd,
                1m) +
            GetParameter(
                "holiday_supplement_raised_percent",
                account.EarningPeriodEnd,
                0m);
        var earned = HolidayAdministrationCalculator
            .GetTotalFundedAmount(account);
        var liability = HolidayAdministrationCalculator.CalculateLiabilityDkk(
            salary,
            account.Balance,
            earned,
            percentage,
            supplement);

        return (
            salary,
            percentage,
            supplement,
            liability,
            missingSalaryDate);
    }
}
