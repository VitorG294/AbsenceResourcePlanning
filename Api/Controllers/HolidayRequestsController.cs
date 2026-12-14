
using System.Security.Claims;
using Api.Dtos;
using Infrastructure.Data;
using Infrastructure.Entities;
using LinqToDB;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "Employee")]
public class HolidayRequestsController : ControllerBase
{
    private readonly AbsenceResourcePlanningDataConnection _db;

    public HolidayRequestsController(
        AbsenceResourcePlanningDataConnection db)
    {
        _db = db;
    }

    [HttpGet]
    [Authorize(Policy = "Accounting")]
    public ActionResult<IEnumerable<HolidayRequestResponse>>
        GetHolidayRequests()
    {
        var requests = _db.HolidayRequests
            .Select(r => new HolidayRequestResponse
            {
                HolidayRequestId = r.HolidayRequestId,
                EmployeeId = r.EmployeeId,
                AccountType = r.AccountType,
                StartDate = r.StartDate,
                EndDate = r.EndDate,
                SubmittedAt = r.SubmittedAt,
                Status = r.Status,
                ReviewedByEmployeeId = r.ReviewedByEmployeeId,
                ReviewedAt = r.ReviewedAt,
                DecisionComment = r.DecisionComment
            })
            .ToList();

        return Ok(requests);
    }

    [HttpGet("{id:guid}")]
    public ActionResult<HolidayRequestResponse>
        GetHolidayRequest(Guid id)
    {
        var request = _db.HolidayRequests
            .Where(r => r.HolidayRequestId == id)
            .Select(r => new HolidayRequestResponse
            {
                HolidayRequestId = r.HolidayRequestId,
                EmployeeId = r.EmployeeId,
                AccountType = r.AccountType,
                StartDate = r.StartDate,
                EndDate = r.EndDate,
                SubmittedAt = r.SubmittedAt,
                Status = r.Status,
                ReviewedByEmployeeId = r.ReviewedByEmployeeId,
                ReviewedAt = r.ReviewedAt,
                DecisionComment = r.DecisionComment
            })
            .FirstOrDefault();

        if (request == null)
        {
            return NotFound();
        }

        if (!CanAccessEmployee(request.EmployeeId))
        {
            return Forbid();
        }

        return Ok(request);
    }

    [HttpGet("employee/{employeeId:guid}")]
    public ActionResult<IEnumerable<HolidayRequestResponse>>
        GetEmployeeHolidayRequests(Guid employeeId)
    {
        if (!CanAccessEmployee(employeeId))
        {
            return Forbid();
        }

        var requests = _db.HolidayRequests
            .Where(r => r.EmployeeId == employeeId)
            .Select(r => new HolidayRequestResponse
            {
                HolidayRequestId = r.HolidayRequestId,
                EmployeeId = r.EmployeeId,
                AccountType = r.AccountType,
                StartDate = r.StartDate,
                EndDate = r.EndDate,
                SubmittedAt = r.SubmittedAt,
                Status = r.Status,
                ReviewedByEmployeeId = r.ReviewedByEmployeeId,
                ReviewedAt = r.ReviewedAt,
                DecisionComment = r.DecisionComment
            })
            .ToList();

        return Ok(requests);
    }

    [HttpPost]
    public async Task<ActionResult<HolidayRequestResponse>>
        CreateHolidayRequest(CreateHolidayRequest request)
    {
        var authenticatedEmployeeId = GetAuthenticatedEmployeeId();

        if (authenticatedEmployeeId == null ||
            authenticatedEmployeeId.Value != request.EmployeeId)
        {
            return Forbid();
        }

        if (request.StartDate > request.EndDate)
        {
            return BadRequest(new
            {
                Message = "The start date cannot be after the end date."
            });
        }

        var employeeExists = _db.Employees
            .Any(e => e.EmployeeId == request.EmployeeId);

        if (!employeeExists)
        {
            return NotFound(new
            {
                Message = "The employee does not exist."
            });
        }

        var overlappingRequest = _db.HolidayRequests
            .Any(r =>
                r.EmployeeId == request.EmployeeId &&
                (r.Status == HolidayRequestStatus.Pending ||
                 r.Status == HolidayRequestStatus.Approved) &&
                request.StartDate <= r.EndDate &&
                request.EndDate >= r.StartDate);

        if (overlappingRequest)
        {
            return Conflict(new
            {
                Message = "The employee already has a pending or approved holiday request for some of these dates."
            });
        }

        var accountExists = _db.HolidayAccounts
            .Where(a =>
                a.EmployeeId == request.EmployeeId &&
                a.AccountType == request.AccountType &&
                a.UsagePeriodStart <= request.StartDate &&
                a.UsagePeriodEnd >= request.EndDate)
            .Any();

        if (!accountExists)
        {
            return BadRequest(new
            {
                Message = "The employee does not have this holiday account."
            });
        }

        var nonWorkingDates = _db.NonWorkingDays
            .Where(d =>
                d.Date >= request.StartDate &&
                d.Date <= request.EndDate)
            .Select(d => d.Date)
            .ToList();

        var workingDayCount = 0;
        for (var date = request.StartDate;
             date <= request.EndDate;
             date = date.AddDays(1))
        {
            if (date.DayOfWeek != DayOfWeek.Saturday &&
                date.DayOfWeek != DayOfWeek.Sunday &&
                !nonWorkingDates.Contains(date))
            {
                workingDayCount++;
            }
        }

        var isSummerWindow = request.StartDate.Month >= 5 &&
                             request.StartDate.Month <= 9 &&
                             request.EndDate.Month >= 5 &&
                             request.EndDate.Month <= 9 &&
                             request.StartDate.Year == request.EndDate.Year;

        if (isSummerWindow &&
            workingDayCount >= 15 &&
            request.AccountType == HolidayAccountType.Weeks1To5)
        {
            var mainHolidayNoticeMonths = GetEffectiveDecimalParameter(
                "main_holiday_notice_months",
                request.StartDate,
                3m);

            if (DateOnly.FromDateTime(DateTime.UtcNow)
                .AddMonths((int)mainHolidayNoticeMonths) > request.StartDate)
            {
                return BadRequest(new
                {
                    Message =
                        "Main holiday requires notice of at least " +
                        $"{mainHolidayNoticeMonths} months."
                });
            }
        }
        else if (request.AccountType == HolidayAccountType.Weeks1To5)
        {
            var otherHolidayNoticeMonths = GetEffectiveDecimalParameter(
                "other_holiday_notice_months",
                request.StartDate,
                1m);

            if (DateOnly.FromDateTime(DateTime.UtcNow)
                .AddMonths((int)otherHolidayNoticeMonths) > request.StartDate)
            {
                return BadRequest(new
                {
                    Message =
                        "Other holiday requires notice of at least " +
                        $"{otherHolidayNoticeMonths} month(s)."
                });
            }
        }

        var holidayRequest = new HolidayRequest
        {
            EmployeeId = request.EmployeeId,
            AccountType = request.AccountType,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            SubmittedAt = DateTimeOffset.UtcNow,
            Status = HolidayRequestStatus.Pending
        };

        await _db.InsertAsync(holidayRequest);

        var response = new HolidayRequestResponse
        {
            HolidayRequestId = holidayRequest.HolidayRequestId,
            EmployeeId = holidayRequest.EmployeeId,
            AccountType = holidayRequest.AccountType,
            StartDate = holidayRequest.StartDate,
            EndDate = holidayRequest.EndDate,
            SubmittedAt = holidayRequest.SubmittedAt,
            Status = holidayRequest.Status
        };

        return CreatedAtAction(
            nameof(GetHolidayRequest),
            new { id = holidayRequest.HolidayRequestId },
            response);
    }

    [HttpPut("{id:guid}/approve")]
    [Authorize(Policy = "Accounting")]
    public Task<IActionResult> ApproveHolidayRequest(
        Guid id,
        ReviewHolidayRequest review)
    {
        return ReviewRequest(id, review, HolidayRequestStatus.Approved);
    }

    [HttpPut("{id:guid}/reject")]
    [Authorize(Policy = "Accounting")]
    public Task<IActionResult> RejectHolidayRequest(
        Guid id,
        ReviewHolidayRequest review)
    {
        return ReviewRequest(id, review, HolidayRequestStatus.Rejected);
    }

    [HttpPut("{id:guid}/cancel")]
    public async Task<IActionResult> CancelHolidayRequest(Guid id)
    {
        var request = _db.HolidayRequests
            .FirstOrDefault(r => r.HolidayRequestId == id);

        if (request == null)
        {
            return NotFound();
        }

        if (!CanAccessEmployee(request.EmployeeId))
        {
            return Forbid();
        }

        if (request.Status != HolidayRequestStatus.Pending)
        {
            return BadRequest(
                "Only pending requests can be cancelled.");
        }

        request.Status = HolidayRequestStatus.Cancelled;
        request.DecisionComment = "Cancelled by employee.";
        request.ReviewedAt = DateTimeOffset.UtcNow;

        await _db.UpdateAsync(request);

        return NoContent();
    }

    private async Task<IActionResult> ReviewRequest(
        Guid id,
        ReviewHolidayRequest review,
        HolidayRequestStatus newStatus)
    {
        var reviewerEmployeeId = GetAuthenticatedEmployeeId();

        if (reviewerEmployeeId == null ||
            reviewerEmployeeId.Value != review.ReviewedByEmployeeId)
        {
            return Forbid();
        }

        var request = _db.HolidayRequests
            .FirstOrDefault(r => r.HolidayRequestId == id);

        if (request == null)
        {
            return NotFound();
        }

        if (request.EmployeeId == reviewerEmployeeId.Value)
        {
            return Forbid();
        }

        if (request.Status != HolidayRequestStatus.Pending)
        {
            return BadRequest(
                "Only pending requests can be reviewed.");
        }

        var reviewerExists = _db.Employees
            .Any(e => e.EmployeeId == reviewerEmployeeId.Value);

        if (!reviewerExists)
        {
            return NotFound(
                "The reviewing employee does not exist.");
        }

        if (newStatus == HolidayRequestStatus.Approved)
        {
            var schedules = _db.EmployeeWorkSchedules
                .Where(s =>
                    s.EmployeeId == request.EmployeeId &&
                    s.EffectiveFrom <= request.EndDate &&
                    (s.EffectiveUntil == null ||
                     s.EffectiveUntil >= request.StartDate))
                .ToList();

            var nonWorkingDates = _db.NonWorkingDays
                .Where(d =>
                    d.Date >= request.StartDate &&
                    d.Date <= request.EndDate)
                .Select(d => d.Date)
                .ToList();

            var workingDays = new List<(DateOnly Date, decimal Hours)>();
            var missingSchedules = new List<DateOnly>();

            for (var date = request.StartDate;
                 date <= request.EndDate;
                 date = date.AddDays(1))
            {
                if (date.DayOfWeek == DayOfWeek.Saturday ||
                    date.DayOfWeek == DayOfWeek.Sunday)
                {
                    continue;
                }

                if (nonWorkingDates.Contains(date))
                {
                    continue;
                }

                var schedule = schedules
                    .Where(s =>
                        s.DayOfWeek == date.DayOfWeek &&
                        s.EffectiveFrom <= date &&
                        (s.EffectiveUntil == null ||
                         s.EffectiveUntil >= date))
                    .OrderByDescending(s => s.EffectiveFrom)
                    .FirstOrDefault();

                decimal workingHours;

                if (schedule != null)
                {
                    workingHours = schedule.WorkingHours;
                }
                else
                {
                    workingHours = 0m;
                    missingSchedules.Add(date);
                }

                if (workingHours > 0)
                {
                    workingDays.Add((date, workingHours));
                }
            }

            var hoursToDeduct = workingDays.Sum(day => day.Hours);
            var decimalAmountToDeduct = hoursToDeduct;

            if (decimalAmountToDeduct <= 0)
            {
                return BadRequest(
                    "The request contains no working hours.");
            }

            if (missingSchedules.Count > 0)
            {
                return BadRequest(
                    "The employee has no work schedule for every requested working day.");
            }

            var eligibleAccounts = _db.HolidayAccounts
                .Where(a =>
                    a.EmployeeId == request.EmployeeId &&
                    a.AccountType == request.AccountType &&
                    a.UsagePeriodStart <= request.StartDate &&
                    a.UsagePeriodEnd >= request.EndDate)
                .OrderBy(a => a.UsagePeriodEnd)
                .ThenBy(a => a.EarningPeriodStart)
                .ToList();

            var allocations = new List<(HolidayAccount Account, decimal Amount)>();
            var remainingToDeduct = decimalAmountToDeduct;

            foreach (var account in eligibleAccounts
                         .Where(a => a.TransferredIn > 0)
                         .OrderBy(a => a.UsagePeriodEnd)
                         .ThenBy(a => a.EarningPeriodStart))
            {
                var amount = Math.Min(
                    Math.Min(account.Balance, account.TransferredIn),
                    remainingToDeduct);
                if (amount > 0)
                {
                    allocations.Add((account, amount));
                    remainingToDeduct -= amount;
                }
            }

            foreach (var account in eligibleAccounts)
            {
                var alreadyAllocated = allocations
                    .Where(a => a.Account.HolidayAccountId ==
                                account.HolidayAccountId)
                    .Sum(a => a.Amount);
                var amount = Math.Min(
                    account.Balance - alreadyAllocated,
                    remainingToDeduct);
                if (amount > 0)
                {
                    allocations.Add((account, amount));
                    remainingToDeduct -= amount;
                }
            }

            if (remainingToDeduct > 0)
            {
                return BadRequest(
                    eligibleAccounts.Count == 0
                        ? "The requested dates are outside an account usage period."
                        : "The employee does not have enough holiday balance across eligible periods.");
            }

            var accountAllocations = allocations
                .GroupBy(a => a.Account.HolidayAccountId)
                .Select(group => (
                    Account: group.First().Account,
                    Amount: group.Sum(a => a.Amount)))
                .ToList();

            using var transaction = _db.BeginTransaction();

            foreach (var allocation in accountAllocations)
            {
                var account = allocation.Account;
                account.Balance -= allocation.Amount;
                account.TakenInCurrentPeriod += allocation.Amount;
                var transferredUsed = Math.Min(
                    allocation.Amount,
                    account.TransferredIn);
                account.TransferredIn -= transferredUsed;
                account.TransferredInUsed += transferredUsed;

                await _db.UpdateAsync(account);

                var remainingToMarkUsed = allocation.Amount;
                var transferAgreements = _db.HolidayTransferAgreements
                    .Where(a =>
                        a.EmployeeId == request.EmployeeId &&
                        a.AccountType == request.AccountType &&
                        a.FromPeriodEnd == account.EarningPeriodEnd &&
                        a.UsedAmount < a.TransferredAmount)
                    .OrderBy(a => a.AgreementDate)
                    .ToList();

                foreach (var agreement in transferAgreements)
                {
                    if (remainingToMarkUsed <= 0)
                    {
                        break;
                    }

                    var available =
                        agreement.TransferredAmount - agreement.UsedAmount;
                    var used = Math.Min(available, remainingToMarkUsed);
                    agreement.UsedAmount += used;
                    remainingToMarkUsed -= used;
                    await _db.UpdateAsync(agreement);
                }

                await _db.InsertAsync(new HolidayAccountTransaction
                {
                    HolidayAccountId = account.HolidayAccountId,
                    TransactionType = HolidayTransactionType.HolidayTaken,
                    Amount = -allocation.Amount,
                    TransactionDate = DateOnly.FromDateTime(DateTime.UtcNow),
                    Description = $"Holiday request {request.HolidayRequestId} approved."
                });
            }

            var remainingByAccount = accountAllocations.ToDictionary(
                allocation => allocation.Account.HolidayAccountId,
                allocation => allocation.Amount);
            foreach (var workingDay in workingDays)
            {
                var remainingDayHours = workingDay.Hours;
                while (remainingDayHours > 0)
                {
                    var allocation = accountAllocations.FirstOrDefault(a =>
                        remainingByAccount[a.Account.HolidayAccountId] > 0);
                    if (allocation.Account == null)
                    {
                        throw new InvalidOperationException(
                            "Holiday-day allocation does not match the approved request balance.");
                    }

                    var hours = Math.Min(
                        remainingByAccount[allocation.Account.HolidayAccountId],
                        remainingDayHours);
                    await _db.InsertAsync(new HolidayRequestDay
                    {
                        HolidayRequestId = request.HolidayRequestId,
                        HolidayAccountId = allocation.Account.HolidayAccountId,
                        Date = workingDay.Date,
                        DaysDeducted = request.AccountType ==
                            HolidayAccountType.Weeks1To5
                            ? hours / workingDay.Hours
                            : 0m,
                        HoursDeducted = hours
                    });

                    remainingByAccount[allocation.Account.HolidayAccountId] -=
                        hours;
                    remainingDayHours -= hours;
                }
            }

            request.Status = newStatus;
            request.ReviewedByEmployeeId = reviewerEmployeeId.Value;
            request.ReviewedAt = DateTimeOffset.UtcNow;
            request.DecisionComment = review.DecisionComment;

            await _db.UpdateAsync(request);

            transaction.Commit();

            return NoContent();
        }

        request.Status = newStatus;
        request.ReviewedByEmployeeId = reviewerEmployeeId.Value;
        request.ReviewedAt = DateTimeOffset.UtcNow;
        request.DecisionComment = review.DecisionComment;

        await _db.UpdateAsync(request);

        return NoContent();
    }

    private Guid? GetAuthenticatedEmployeeId()
    {
        var employeeId = User.FindFirst("EmployeeId")?.Value;

        return Guid.TryParse(employeeId, out var parsedEmployeeId)
            ? parsedEmployeeId
            : null;
    }

    private bool CanAccessEmployee(Guid employeeId)
    {
        return User.IsInRole("Accounting") ||
               GetAuthenticatedEmployeeId() == employeeId;
    }

    private decimal GetEffectiveDecimalParameter(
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
