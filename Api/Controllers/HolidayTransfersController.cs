using Api.Dtos;
using Infrastructure.Data;
using Infrastructure.Entities;
using LinqToDB;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Service;

namespace Api.Controllers;

[ApiController]
[Route("api/holiday-transfers")]
[Authorize(Policy = "Accounting")]
public class HolidayTransfersController : ControllerBase
{
    private readonly AbsenceResourcePlanningDataConnection _db;

    public HolidayTransfersController(
        AbsenceResourcePlanningDataConnection db)
    {
        _db = db;
    }

    [HttpGet("employee/{employeeId:guid}")]
    public ActionResult<IEnumerable<HolidayTransferAgreement>>
        Get(Guid employeeId)
    {
        return Ok(_db.HolidayTransferAgreements
            .Where(a => a.EmployeeId == employeeId)
            .OrderBy(a => a.AgreementDate)
            .ToList());
    }

    [HttpPost]
    public async Task<ActionResult<HolidayTransferAgreement>> Create(
        HolidayTransferAgreementRequest request)
    {
        if (!_db.Employees.Any(e => e.EmployeeId == request.EmployeeId))
        {
            return NotFound("The employee does not exist.");
        }

        var account = _db.HolidayAccounts
            .FirstOrDefault(a =>
                a.EmployeeId == request.EmployeeId &&
                a.AccountType == request.AccountType &&
                a.EarningPeriodEnd == request.FromPeriodEnd);

        if (account == null)
        {
            return BadRequest("The employee does not have this holiday account.");
        }

        var weeks1To5DeadlineMonthValue = GetParameter(
            "weeks_1_5_transfer_deadline_month",
            request.AgreementDate,
            12m);
        var weeks1To5DeadlineDayValue = GetParameter(
            "weeks_1_5_transfer_deadline_day",
            request.AgreementDate,
            31m);
        var week6DeadlineMonthValue = GetParameter(
            "week_6_transfer_deadline_month",
            request.AgreementDate,
            9m);
        var week6DeadlineDayValue = GetParameter(
            "week_6_transfer_deadline_day",
            request.AgreementDate,
            30m);
        if (new[]
            {
                weeks1To5DeadlineMonthValue,
                weeks1To5DeadlineDayValue,
                week6DeadlineMonthValue,
                week6DeadlineDayValue
            }.Any(value => value != decimal.Truncate(value)))
        {
            return BadRequest(
                "Configured transfer deadline month and day values must be whole numbers.");
        }

        var deadlineValid = HolidayAdministrationCalculator
            .IsTransferDeadlineValid(
                request.AccountType,
                request.AgreementDate,
                request.FromPeriodEnd,
                (int)weeks1To5DeadlineMonthValue,
                (int)weeks1To5DeadlineDayValue,
                (int)week6DeadlineMonthValue,
                (int)week6DeadlineDayValue);

        if (!deadlineValid)
        {
            return BadRequest(
                "The written transfer agreement was not made before the statutory deadline.");
        }

        if (request.TransferredAmount <= 0)
        {
            return BadRequest("The transfer amount must be greater than zero.");
        }

        var alreadyAgreed = _db.HolidayTransferAgreements
            .Where(a =>
                a.EmployeeId == request.EmployeeId &&
                a.AccountType == request.AccountType &&
                a.FromPeriodEnd == request.FromPeriodEnd)
            .Sum(a => (decimal?)a.TransferredAmount) ?? 0m;
        var earned = HolidayAdministrationCalculator
            .GetTotalFundedAmount(account);
        var fifthWeekAvailable =
            HolidayAdministrationCalculator.GetFifthWeekPayoutAmount(
                account.Balance,
                earned,
                account.TakenInCurrentPeriod,
                0m);
        var maximumTransfer = request.AccountType ==
            HolidayAccountType.Weeks1To5
            ? fifthWeekAvailable
            : account.Balance;

        if (alreadyAgreed + request.TransferredAmount > maximumTransfer)
        {
            return BadRequest(
                "The transfer exceeds the unused amount eligible for transfer.");
        }

        var agreement = new HolidayTransferAgreement
        {
            EmployeeId = request.EmployeeId,
            AccountType = request.AccountType,
            AgreementDate = request.AgreementDate,
            FromPeriodEnd = request.FromPeriodEnd,
            TransferredAmount = request.TransferredAmount,
            DocumentReference = request.DocumentReference
        };

        using var transaction = _db.BeginTransaction();
        await _db.InsertAsync(agreement);

        await _db.InsertAsync(new HolidayAccountTransaction
        {
            HolidayAccountId = account.HolidayAccountId,
            TransactionType = HolidayTransactionType.Transfer,
            Amount = 0,
            TransactionDate = request.AgreementDate,
            Description = $"Written transfer agreement {agreement.HolidayTransferAgreementId} recorded."
        });

        transaction.Commit();
        return Created($"/api/holiday-transfers/employee/{request.EmployeeId}", agreement);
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
