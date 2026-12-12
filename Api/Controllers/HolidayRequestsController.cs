
using Api.Dtos;
using Infrastructure.Data;
using Infrastructure.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HolidayRequestsController : ControllerBase
{
    private readonly AbsenceResourcePlanningDbContext _dbContext;

    public HolidayRequestsController(
        AbsenceResourcePlanningDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // GET: api/holidayrequests
    [HttpGet]
    public async Task<ActionResult<IEnumerable<HolidayRequestResponse>>>
        GetHolidayRequests()
    {
        var requests = await _dbContext.HolidayRequests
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
            .ToListAsync();

        return Ok(requests);
    }

    // GET: api/holidayrequests/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<HolidayRequestResponse>>
        GetHolidayRequest(Guid id)
    {
        var request = await _dbContext.HolidayRequests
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
            .FirstOrDefaultAsync();

        if (request == null)
        {
            return NotFound();
        }

        return Ok(request);
    }

    // GET: api/holidayrequests/employee/{employeeId}
    [HttpGet("employee/{employeeId:guid}")]
    public async Task<ActionResult<IEnumerable<HolidayRequestResponse>>>
        GetEmployeeHolidayRequests(Guid employeeId)
    {
        var requests = await _dbContext.HolidayRequests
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
            .ToListAsync();

        return Ok(requests);
    }

    // POST: api/holidayrequests
    [HttpPost]
    public async Task<ActionResult<HolidayRequestResponse>>
        CreateHolidayRequest(CreateHolidayRequest request)
    {
        if (request.StartDate > request.EndDate)
        {
            return BadRequest(new
            {
                Message = "The start date cannot be after the end date."
            });
        }

        var employeeExists = await _dbContext.Employees
            .AnyAsync(e => e.EmployeeId == request.EmployeeId);

        if (!employeeExists)
        {
            return NotFound(new
            {
                Message = "The employee does not exist."
            });
        }

        var overlappingRequest = await _dbContext.HolidayRequests
            .AnyAsync(r =>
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

        var accountExists = await _dbContext.HolidayAccounts
            .AnyAsync(a =>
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

        _dbContext.HolidayRequests.Add(holidayRequest);

        await _dbContext.SaveChangesAsync();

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

    // PUT: api/holidayrequests/{id}/approve
    [HttpPut("{id:guid}/approve")]
    public Task<IActionResult> ApproveHolidayRequest(
        Guid id,
        ReviewHolidayRequest review)
    {
        return ReviewRequest(id, review, HolidayRequestStatus.Approved);
    }

    // PUT: api/holidayrequests/{id}/reject
    [HttpPut("{id:guid}/reject")]
    public Task<IActionResult> RejectHolidayRequest(
        Guid id,
        ReviewHolidayRequest review)
    {
        return ReviewRequest(id, review, HolidayRequestStatus.Rejected);
    }

    // PUT: api/holidayrequests/{id}/cancel
    [HttpPut("{id:guid}/cancel")]
    public async Task<IActionResult> CancelHolidayRequest(Guid id)
    {
        var request = await _dbContext.HolidayRequests
            .FirstOrDefaultAsync(r => r.HolidayRequestId == id);

        if (request == null)
        {
            return NotFound();
        }

        if (request.Status != HolidayRequestStatus.Pending)
        {
            return BadRequest(
                "Only pending requests can be cancelled.");
        }

        request.Status = HolidayRequestStatus.Cancelled;
        request.DecisionComment = "Cancelled by employee.";
        request.ReviewedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync();

        return NoContent();
    }

    private async Task<IActionResult> ReviewRequest(
        Guid id,
        ReviewHolidayRequest review,
        HolidayRequestStatus newStatus)
    {
        var request = await _dbContext.HolidayRequests
            .FirstOrDefaultAsync(r => r.HolidayRequestId == id);

        if (request == null)
        {
            return new NotFoundResult();
        }

        if (request.Status != HolidayRequestStatus.Pending)
        {
            return new BadRequestObjectResult(
                "Only pending requests can be reviewed.");
        }

        var reviewerExists = await _dbContext.Employees
            .AnyAsync(e => e.EmployeeId == review.ReviewedByEmployeeId);

        if (!reviewerExists)
        {
            return new NotFoundObjectResult(
                "The reviewing employee does not exist.");
        }

        if (newStatus == HolidayRequestStatus.Approved)
        {
            var account = await _dbContext.HolidayAccounts
                .FirstOrDefaultAsync(a =>
                    a.EmployeeId == request.EmployeeId &&
                    a.AccountType == request.AccountType);

            if (account == null)
            {
                return new BadRequestObjectResult(
                    "The employee does not have this holiday account.");
            }

            if (request.StartDate < account.UsagePeriodStart ||
                request.EndDate > account.UsagePeriodEnd)
            {
                return new BadRequestObjectResult(
                    "The requested dates are outside the account usage period.");
            }

            var schedules = await _dbContext.EmployeeWorkSchedules
                .Where(s =>
                    s.EmployeeId == request.EmployeeId &&
                    s.EffectiveFrom <= request.EndDate &&
                    (s.EffectiveUntil == null ||
                     s.EffectiveUntil >= request.StartDate))
                .ToListAsync();

            var nonWorkingDates = await _dbContext.NonWorkingDays
                .Where(d =>
                    d.Date >= request.StartDate &&
                    d.Date <= request.EndDate)
                .Select(d => d.Date)
                .ToListAsync();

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

                if (schedules.Count > 0)
                {
                    if (schedule == null || schedule.WorkingHours <= 0)
                    {
                        continue;
                    }

                    workingDays.Add((date, schedule.WorkingHours));
                }
                else if (date.DayOfWeek != DayOfWeek.Saturday &&
                         date.DayOfWeek != DayOfWeek.Sunday)
                {
                    workingDays.Add((date, 0));
                }
            }

            var daysToDeduct = workingDays.Count;

            if (daysToDeduct == 0)
            {
                return new BadRequestObjectResult(
                    "The request contains no working days.");
            }

            if (account.Balance < daysToDeduct)
            {
                return new BadRequestObjectResult(
                    "The employee does not have enough holiday balance.");
            }

            account.Balance -= daysToDeduct;

            foreach (var workingDay in workingDays)
            {
                _dbContext.HolidayRequestDays.Add(new HolidayRequestDay
                {
                    HolidayRequestId = request.HolidayRequestId,
                    Date = workingDay.Date,
                    DaysDeducted = 1,
                    HoursDeducted = workingDay.Hours
                });
            }

            _dbContext.HolidayAccountTransactions.Add(
                new HolidayAccountTransaction
                {
                    HolidayAccountId = account.HolidayAccountId,
                    TransactionType = HolidayTransactionType.HolidayTaken,
                    Amount = -daysToDeduct,
                    TransactionDate = DateOnly.FromDateTime(DateTime.UtcNow),
                    Description = $"Holiday request {request.HolidayRequestId} approved."
                });
        }

        request.Status = newStatus;
        request.ReviewedByEmployeeId = review.ReviewedByEmployeeId;
        request.ReviewedAt = DateTimeOffset.UtcNow;
        request.DecisionComment = review.DecisionComment;

        await _dbContext.SaveChangesAsync();

        return new NoContentResult();
    }
}
