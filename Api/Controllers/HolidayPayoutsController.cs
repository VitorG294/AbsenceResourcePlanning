using Api.Dtos;
using Infrastructure.Data;
using Infrastructure.Entities;
using LinqToDB;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Service;

namespace Api.Controllers;

[ApiController]
[Route("api/holiday-payouts")]
[Authorize(Policy = "Accounting")]
public class HolidayPayoutsController : ControllerBase
{
    private readonly AbsenceResourcePlanningDataConnection _db;

    public HolidayPayoutsController(
        AbsenceResourcePlanningDataConnection db)
    {
        _db = db;
    }

    [HttpGet]
    public ActionResult<IEnumerable<HolidayPayout>> Get()
    {
        return Ok(_db.HolidayPayouts
            .OrderByDescending(p => p.TriggerDate)
            .ToList());
    }

    [HttpGet("employee/{employeeId:guid}")]
    public ActionResult<IEnumerable<HolidayPayout>> GetEmployee(Guid employeeId)
    {
        return Ok(_db.HolidayPayouts
            .Where(p => p.EmployeeId == employeeId)
            .OrderByDescending(p => p.TriggerDate)
            .ToList());
    }

    [HttpPost]
    public async Task<ActionResult<HolidayPayout>> Create(
        HolidayPayoutRequest request)
    {
        var account = _db.HolidayAccounts
            .FirstOrDefault(a =>
                a.HolidayAccountId == request.HolidayAccountId &&
                a.EmployeeId == request.EmployeeId &&
                a.AccountType == request.AccountType);

        if (account == null)
        {
            return BadRequest("The employee does not have this holiday account.");
        }

        var employee = _db.Employees
            .FirstOrDefault(e => e.EmployeeId == request.EmployeeId);
        if (employee == null)
        {
            return NotFound("The employee does not exist.");
        }

        if (!TryCalculateQualifyingSalary(
                employee,
                account,
                request.TriggerDate,
                out var qualifyingSalary,
                out var missingSalaryDate))
        {
            return Conflict(
                $"Salary history is missing for {missingSalaryDate:yyyy-MM-dd}; add salary history before creating this payout.");
        }

        var percentage = request.AccountType ==
            HolidayAccountType.Weeks1To5
            ? GetParameter(
                "weeks_1_5_payout_percent",
                request.TriggerDate,
                12.5m)
            : GetParameter(
                "week_6_payout_percent",
                request.TriggerDate,
                2.5m);

        var earned = HolidayAdministrationCalculator
            .GetTotalFundedAmount(account);
        var supplement = GetParameter(
                "holiday_supplement_base_percent",
                account.EarningPeriodEnd,
                1m) +
            GetParameter(
                "holiday_supplement_raised_percent",
                account.EarningPeriodEnd,
                0m);
        var amount = HolidayAdministrationCalculator.CalculateLiabilityDkk(
            qualifyingSalary,
            account.Balance,
            earned,
            percentage,
            supplement);

        var payout = new HolidayPayout
        {
            HolidayAccountId = account.HolidayAccountId,
            EmployeeId = request.EmployeeId,
            AccountType = request.AccountType,
            Trigger = request.Trigger,
            BalanceAtTrigger = account.Balance,
            AmountDkk = amount,
            PercentageUsed = percentage,
            TriggerDate = request.TriggerDate,
            Status = HolidayPayoutStatus.Pending,
            Note = request.Note,
            Destination = GetDestination(request)
        };

        await _db.InsertAsync(payout);
        return Created($"/api/holiday-payouts/{payout.HolidayPayoutId}", payout);
    }

    [HttpPut("{id:guid}/pay")]
    public async Task<IActionResult> MarkPaid(
        Guid id,
        [FromQuery] DateOnly? paidDate)
    {
        var payout = _db.HolidayPayouts
            .FirstOrDefault(p => p.HolidayPayoutId == id);

        if (payout == null)
        {
            return NotFound();
        }

        if (payout.Status == HolidayPayoutStatus.Paid)
        {
            return NoContent();
        }

        if (payout.Status == HolidayPayoutStatus.Cancelled)
        {
            return BadRequest("A cancelled payout cannot be marked as paid.");
        }

        using var transaction = _db.BeginTransaction();
        payout.Status = HolidayPayoutStatus.Paid;
        payout.PaidDate = paidDate ?? DateOnly.FromDateTime(DateTime.UtcNow);

        await _db.UpdateAsync(payout);

        var account = _db.HolidayAccounts
            .FirstOrDefault(a =>
                a.HolidayAccountId == payout.HolidayAccountId &&
                a.EmployeeId == payout.EmployeeId);

        if (account != null)
        {
            if (account.Balance < payout.BalanceAtTrigger)
            {
                return Conflict(
                    "The holiday account no longer has enough balance to settle this payout.");
            }

            account.Balance -= payout.BalanceAtTrigger;
            await _db.UpdateAsync(account);
            await _db.InsertAsync(new HolidayAccountTransaction
            {
                HolidayAccountId = account.HolidayAccountId,
                TransactionType = HolidayTransactionType.Payout,
                Amount = -payout.BalanceAtTrigger,
                TransactionDate = payout.PaidDate.Value,
                Description = $"Holiday payout {payout.HolidayPayoutId} paid."
            });
        }

        transaction.Commit();
        return NoContent();
    }

    [HttpPut("{id:guid}/feriepengeinfo")]
    public async Task<IActionResult> MarkReportedToFeriepengeInfo(Guid id)
    {
        var payout = _db.HolidayPayouts
            .FirstOrDefault(p => p.HolidayPayoutId == id);

        if (payout == null)
        {
            return NotFound();
        }

        if (payout.AccountType != HolidayAccountType.Weeks1To5 ||
            payout.Trigger is not
                (HolidayPayoutTrigger.Resignation or
                 HolidayPayoutTrigger.Dismissal))
        {
            return BadRequest(
                "Only first-five-week resignation or dismissal payouts are reported through Feriepengeinfo.");
        }

        payout.ReportedToFeriepengeInfo = true;
        await _db.UpdateAsync(payout);

        return NoContent();
    }

    [HttpPut("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id)
    {
        var payout = _db.HolidayPayouts
            .FirstOrDefault(p => p.HolidayPayoutId == id);

        if (payout == null)
        {
            return NotFound();
        }

        if (payout.Status == HolidayPayoutStatus.Paid)
        {
            return BadRequest("A paid payout cannot be cancelled.");
        }

        payout.Status = HolidayPayoutStatus.Cancelled;
        await _db.UpdateAsync(payout);

        return NoContent();
    }

    [HttpPost("settle/{employeeId:guid}")]
    public async Task<ActionResult<IEnumerable<HolidayPayout>>> SettleEmployee(
        Guid employeeId)
    {
        var employee = _db.Employees
            .FirstOrDefault(e => e.EmployeeId == employeeId);

        if (employee == null)
        {
            return NotFound("The employee does not exist.");
        }

        if (!employee.EmploymentEndDate.HasValue ||
            !employee.EmploymentEndReason.HasValue)
        {
            return BadRequest(
                "An employment end date and reason are required before settlement.");
        }

        var trigger = employee.EmploymentEndReason.Value switch
        {
            EmploymentEndReason.Resignation =>
                HolidayPayoutTrigger.Resignation,
            EmploymentEndReason.Dismissal =>
                HolidayPayoutTrigger.Dismissal,
            EmploymentEndReason.Retirement =>
                HolidayPayoutTrigger.Retirement,
            EmploymentEndReason.LeavingLabourMarket =>
                HolidayPayoutTrigger.LeavingLabourMarket,
            EmploymentEndReason.Death =>
                HolidayPayoutTrigger.Death,
            _ => HolidayPayoutTrigger.Resignation
        };

        var accounts = _db.HolidayAccounts
            .Where(a =>
                a.EmployeeId == employeeId &&
                a.Balance > 0)
            .ToList();

        var qualifyingSalaryByAccount = new Dictionary<Guid, decimal>();
        foreach (var account in accounts)
        {
            var existing = _db.HolidayPayouts
                .Any(p =>
                    p.EmployeeId == employeeId &&
                    p.HolidayAccountId == account.HolidayAccountId &&
                    p.AccountType == account.AccountType &&
                    p.Trigger == trigger &&
                    p.TriggerDate == employee.EmploymentEndDate &&
                    p.Status != HolidayPayoutStatus.Cancelled);

            if (existing)
            {
                continue;
            }

            if (!TryCalculateQualifyingSalary(
                    employee,
                    account,
                    employee.EmploymentEndDate.Value,
                    out var salary,
                    out var missingSalaryDate))
            {
                return Conflict(
                    $"Salary history is missing for {missingSalaryDate:yyyy-MM-dd}; add salary history before settling holiday accounts.");
            }

            qualifyingSalaryByAccount[account.HolidayAccountId] = salary;
        }

        var payouts = new List<HolidayPayout>();

        foreach (var account in accounts)
        {
            var existing = _db.HolidayPayouts
                .Any(p =>
                    p.EmployeeId == employeeId &&
                    p.HolidayAccountId == account.HolidayAccountId &&
                    p.AccountType == account.AccountType &&
                    p.Trigger == trigger &&
                    p.TriggerDate == employee.EmploymentEndDate &&
                    p.Status != HolidayPayoutStatus.Cancelled);

            if (existing)
            {
                continue;
            }

            var percentage = account.AccountType ==
                HolidayAccountType.Weeks1To5
                ? GetParameter(
                    "weeks_1_5_payout_percent",
                    employee.EmploymentEndDate.Value,
                    12.5m)
                : GetParameter(
                    "week_6_payout_percent",
                    employee.EmploymentEndDate.Value,
                    2.5m);

            var salary = qualifyingSalaryByAccount[account.HolidayAccountId];
            var earned = HolidayAdministrationCalculator
                .GetTotalFundedAmount(account);
            var supplement = GetParameter(
                    "holiday_supplement_base_percent",
                    account.EarningPeriodEnd,
                    1m) +
                GetParameter(
                    "holiday_supplement_raised_percent",
                    account.EarningPeriodEnd,
                    0m);

            var payout = new HolidayPayout
            {
                HolidayAccountId = account.HolidayAccountId,
                EmployeeId = employeeId,
                AccountType = account.AccountType,
                Trigger = trigger,
                BalanceAtTrigger = account.Balance,
                AmountDkk = HolidayAdministrationCalculator
                    .CalculateLiabilityDkk(
                        salary,
                        account.Balance,
                        earned,
                        percentage,
                        supplement),
                PercentageUsed = percentage,
                TriggerDate = employee.EmploymentEndDate.Value,
                Status = HolidayPayoutStatus.Pending,
                Destination = GetDestination(new HolidayPayoutRequest
                {
                    EmployeeId = employeeId,
                    AccountType = account.AccountType,
                    Trigger = trigger,
                    TriggerDate = employee.EmploymentEndDate.Value
                })
            };

            await _db.InsertAsync(payout);
            payouts.Add(payout);
        }

        return Ok(payouts);
    }

    private bool TryCalculateQualifyingSalary(
        Employee employee,
        HolidayAccount account,
        DateOnly throughDate,
        out decimal qualifyingSalary,
        out DateOnly? missingDate)
    {
        var periodStart = account.EarningPeriodStart >
                          employee.EmploymentStartDate
            ? account.EarningPeriodStart
            : employee.EmploymentStartDate;
        var periodEnd = account.EarningPeriodEnd < throughDate
            ? account.EarningPeriodEnd
            : throughDate;
        if (employee.EmploymentEndDate.HasValue &&
            employee.EmploymentEndDate.Value < periodEnd)
        {
            periodEnd = employee.EmploymentEndDate.Value;
        }

        if (periodStart > periodEnd)
        {
            qualifyingSalary = 0m;
            missingDate = null;
            return true;
        }

        var salaryHistory = _db.SalaryHistories
            .Where(s =>
                s.EmployeeId == employee.EmployeeId &&
                s.EffectiveFrom <= periodEnd &&
                (s.EffectiveUntil == null ||
                 s.EffectiveUntil >= periodStart))
            .ToList();
        missingDate = SalaryPeriodCalculator.FindFirstUncoveredDate(
            salaryHistory,
            periodStart,
            periodEnd);
        if (missingDate.HasValue)
        {
            qualifyingSalary = 0m;
            return false;
        }

        qualifyingSalary = SalaryPeriodCalculator.CalculateQualifyingSalary(
            salaryHistory,
            periodStart,
            periodEnd);
        return true;
    }

    private static HolidayPayoutDestination GetDestination(
        HolidayPayoutRequest request)
    {
        if (request.Trigger is
            HolidayPayoutTrigger.Retirement or
            HolidayPayoutTrigger.LeavingLabourMarket)
        {
            return HolidayPayoutDestination.Direct;
        }

        if (request.Trigger == HolidayPayoutTrigger.Death)
        {
            return HolidayPayoutDestination.Estate;
        }

        if (request.AccountType == HolidayAccountType.Weeks1To5 &&
            (request.Trigger == HolidayPayoutTrigger.Resignation ||
             request.Trigger == HolidayPayoutTrigger.Dismissal))
        {
            return HolidayPayoutDestination.FeriepengeInfo;
        }

        return HolidayPayoutDestination.Direct;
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
}
