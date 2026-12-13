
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
            .Any(a =>
                a.EmployeeId == request.EmployeeId &&
                a.AccountType == request.AccountType);

        if (!accountExists)
        {
            return BadRequest(new
            {
                Message = "The employee does not have this holiday account."
            });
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
            var account = _db.HolidayAccounts
                .FirstOrDefault(a =>
                    a.EmployeeId == request.EmployeeId &&
                    a.AccountType == request.AccountType);

            if (account == null)
            {
                return BadRequest(
                    "The employee does not have this holiday account.");
            }

            if (request.StartDate < account.UsagePeriodStart ||
                request.EndDate > account.UsagePeriodEnd)
            {
                return BadRequest(
                    "The requested dates are outside the account usage period.");
            }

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

            for (var date = request.StartDate;
                 date <= request.EndDate;
                 date = date.AddDays(1))
            {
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
                else if (schedules.Count == 0)
                {
                    workingHours = date.DayOfWeek switch
                    {
                        DayOfWeek.Monday => 7.5m,
                        DayOfWeek.Tuesday => 7.5m,
                        DayOfWeek.Wednesday => 7.5m,
                        DayOfWeek.Thursday => 7.5m,
                        DayOfWeek.Friday => 7m,
                        _ => 0m
                    };
                }
                else
                {
                    workingHours = 0m;
                }

                if (workingHours > 0)
                {
                    workingDays.Add((date, workingHours));
                }
            }

            var hoursToDeduct = workingDays.Sum(day => day.Hours);

            if (hoursToDeduct <= 0)
            {
                return BadRequest(
                    "The request contains no working hours.");
            }

            if (account.Balance < hoursToDeduct)
            {
                return BadRequest(
                    "The employee does not have enough holiday balance.");
            }

            using var transaction = _db.BeginTransaction();

            account.Balance -= hoursToDeduct;

            await _db.UpdateAsync(account);

            foreach (var workingDay in workingDays)
            {
                await _db.InsertAsync(new HolidayRequestDay
                {
                    HolidayRequestId = request.HolidayRequestId,
                    Date = workingDay.Date,
                    DaysDeducted = 1,
                    HoursDeducted = workingDay.Hours
                });
            }

            await _db.InsertAsync(new HolidayAccountTransaction
            {
                HolidayAccountId = account.HolidayAccountId,
                TransactionType = HolidayTransactionType.HolidayTaken,
                Amount = -hoursToDeduct,
                TransactionDate = DateOnly.FromDateTime(DateTime.UtcNow),
                Description = $"Holiday request {request.HolidayRequestId} approved."
            });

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
}
