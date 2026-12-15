using Api.Dtos;
using Infrastructure.Data;
using Infrastructure.Entities;
using LinqToDB;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/holiday-obstacles")]
[Authorize(Policy = "Employee")]
public class HolidayObstaclesController : ControllerBase
{
    private readonly AbsenceResourcePlanningDataConnection _db;

    public HolidayObstaclesController(
        AbsenceResourcePlanningDataConnection db)
    {
        _db = db;
    }

    [HttpGet("employee/{employeeId:guid}")]
    [Authorize(Policy = "Accounting")]
    public ActionResult<IEnumerable<HolidayObstacle>> Get(Guid employeeId)
    {
        return Ok(_db.HolidayObstacles
            .Where(o => o.EmployeeId == employeeId)
            .OrderBy(o => o.StartDate)
            .ToList());
    }

    [HttpPost]
    [Authorize(Policy = "Accounting")]
    public async Task<ActionResult<HolidayObstacle>> Create(
        HolidayObstacleRequest request)
    {
        var employeeExists = _db.Employees.Any(
            e => e.EmployeeId == request.EmployeeId);
        if (!employeeExists)
        {
            return NotFound("The employee does not exist.");
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return BadRequest("A reason is required.");
        }

        if (request.EndDate.HasValue &&
            request.EndDate.Value < request.StartDate)
        {
            return BadRequest("The obstacle end date cannot precede its start date.");
        }

        var requestEntity = request.HolidayRequestId.HasValue
            ? _db.HolidayRequests.FirstOrDefault(r =>
                r.HolidayRequestId == request.HolidayRequestId.Value)
            : null;
        if (request.HolidayRequestId.HasValue && requestEntity == null)
        {
            return NotFound("The holiday request does not exist.");
        }

        if (requestEntity != null &&
            requestEntity.EmployeeId != request.EmployeeId)
        {
            return BadRequest(
                "The holiday request does not belong to this employee.");
        }

        if (requestEntity != null &&
            requestEntity.Status != HolidayRequestStatus.Approved)
        {
            return BadRequest(
                "An obstacle can only be recorded against an approved holiday request.");
        }

        var duplicate = _db.HolidayObstacles.Any(o =>
            o.EmployeeId == request.EmployeeId &&
            o.HolidayRequestId == request.HolidayRequestId &&
            o.Type == request.Type &&
            o.StartDate == request.StartDate &&
            o.EndDate == request.EndDate &&
            o.Reason == request.Reason &&
            o.DocumentationProvided == request.DocumentationProvided);
        if (duplicate)
        {
            return Conflict("This holiday obstacle has already been recorded.");
        }

        var obstacle = new HolidayObstacle
        {
            EmployeeId = request.EmployeeId,
            HolidayRequestId = request.HolidayRequestId,
            Type = request.Type,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Reason = request.Reason,
            DocumentationRequired = request.DocumentationRequired,
            DocumentationProvided = request.DocumentationProvided
        };

        List<HolidayRequestDay> requestDays = requestEntity == null
            ? []
            : _db.HolidayRequestDays
                .Where(d =>
                    d.HolidayRequestId == requestEntity.HolidayRequestId)
                .OrderBy(d => d.Date)
                .ToList();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (requestEntity != null &&
            request.Type is HolidayObstacleType.EmployerCancellation or
                HolidayObstacleType.ForceMajeure &&
            today >= requestEntity.StartDate)
        {
            return BadRequest(
                "An approved holiday cannot be interrupted after it has started.");
        }

        var illnessBeforeHoliday = requestEntity != null &&
            request.Type == HolidayObstacleType.Illness &&
            request.EndDate.HasValue &&
            request.StartDate <= requestEntity.StartDate &&
            request.EndDate.Value >= requestEntity.StartDate;
        var shouldRestoreWholeRequest = requestEntity != null &&
            (request.Type is HolidayObstacleType.EmployerCancellation or
                HolidayObstacleType.ForceMajeure ||
             illnessBeforeHoliday && today < requestEntity.StartDate);

        var restoredDays = new List<HolidayRequestDay>();
        if (shouldRestoreWholeRequest)
        {
            restoredDays = requestDays;
            obstacle.ReplacementDaysPreserved = requestDays.Sum(
                day => day.DaysDeducted);
            obstacle.ReplacementHoursPreserved = requestDays.Sum(
                day => day.HoursDeducted);
            requestEntity!.Status = HolidayRequestStatus.Cancelled;
            requestEntity.DecisionComment =
                $"Cancelled due to {request.Type}: {request.Reason}";
            requestEntity.ReviewedAt = DateTimeOffset.UtcNow;
        }
        else if (requestEntity != null &&
                 request.Type == HolidayObstacleType.Illness &&
                 request.EndDate.HasValue)
        {
            if (request.StartDate > requestEntity.EndDate ||
                request.EndDate.Value < requestEntity.StartDate)
            {
                return BadRequest(
                    "The illness period does not overlap the holiday request.");
            }

            if (request.DocumentationRequired &&
                !request.DocumentationProvided)
            {
                obstacle.ReplacementDaysPreserved = 0m;
                obstacle.ReplacementHoursPreserved = 0m;
            }
            else
            {
                if (!TryGetSickWorkdays(
                    request.EmployeeId,
                    request.StartDate,
                    request.EndDate.Value,
                    out var sickWorkdays,
                    out var missingScheduleDate))
                {
                    return BadRequest(
                        $"A work schedule is missing for {missingScheduleDate:yyyy-MM-dd}; illness replacement cannot be calculated.");
                }

                HashSet<DateOnly> firstFiveDays = illnessBeforeHoliday
                    ? []
                    : requestEntity.AccountType ==
                      HolidayAccountType.Weeks1To5
                    ? sickWorkdays.Take(5).Select(day => day.Date).ToHashSet()
                    : [];
                var qualifyingDates = sickWorkdays
                    .Where(day => !firstFiveDays.Contains(day.Date))
                    .Select(day => day.Date)
                    .ToHashSet();
                restoredDays = requestDays
                    .Where(day => qualifyingDates.Contains(day.Date))
                    .ToList();
                obstacle.ReplacementDaysPreserved = restoredDays.Sum(
                    day => day.DaysDeducted);
                obstacle.ReplacementHoursPreserved = restoredDays.Sum(
                    day => day.HoursDeducted);
            }
        }

        using var transaction = _db.BeginTransaction();
        if (restoredDays.Count > 0)
        {
            await RestoreRequestDays(
                requestEntity!.HolidayRequestId,
                restoredDays,
                obstacle,
                today);
        }

        if (requestEntity != null &&
            requestEntity.Status == HolidayRequestStatus.Cancelled)
        {
            await _db.UpdateAsync(requestEntity);
        }

        await _db.InsertAsync(obstacle);
        transaction.Commit();
        return Created($"/api/holiday-obstacles/employee/{request.EmployeeId}", obstacle);
    }

    private bool TryGetSickWorkdays(
        Guid employeeId,
        DateOnly startDate,
        DateOnly endDate,
        out List<(DateOnly Date, decimal Hours)> sickWorkdays,
        out DateOnly? missingScheduleDate)
    {
        var schedules = _db.EmployeeWorkSchedules
            .Where(s =>
                s.EmployeeId == employeeId &&
                s.EffectiveFrom <= endDate &&
                (s.EffectiveUntil == null || s.EffectiveUntil >= startDate))
            .ToList();
        var nonWorkingDates = _db.NonWorkingDays
            .Where(d => d.Date >= startDate && d.Date <= endDate)
            .Select(d => d.Date)
            .ToHashSet();
        sickWorkdays = [];
        missingScheduleDate = null;

        for (var date = startDate; date <= endDate; date = date.AddDays(1))
        {
            if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ||
                nonWorkingDates.Contains(date))
            {
                continue;
            }

            var schedule = schedules
                .Where(s =>
                    s.DayOfWeek == date.DayOfWeek &&
                    s.EffectiveFrom <= date &&
                    (s.EffectiveUntil == null || s.EffectiveUntil >= date))
                .OrderByDescending(s => s.EffectiveFrom)
                .FirstOrDefault();

            if (schedule == null)
            {
                missingScheduleDate = date;
                return false;
            }

            if (schedule.WorkingHours > 0)
            {
                sickWorkdays.Add((date, schedule.WorkingHours));
            }
        }

        return true;
    }

    private async Task RestoreRequestDays(
        Guid holidayRequestId,
        IReadOnlyCollection<HolidayRequestDay> days,
        HolidayObstacle obstacle,
        DateOnly transactionDate)
    {
        var restorationByAccount = days
            .Where(day => day.HolidayAccountId.HasValue)
            .GroupBy(day => day.HolidayAccountId!.Value)
            .ToDictionary(
                group => group.Key,
                group => group.Sum(day => day.HoursDeducted));
        var unattributedHours = days
            .Where(day => !day.HolidayAccountId.HasValue)
            .Sum(day => day.HoursDeducted);

        if (unattributedHours > 0)
        {
            var transactions = _db.HolidayAccountTransactions
                .Where(t =>
                    t.TransactionType == HolidayTransactionType.HolidayTaken &&
                    t.Description ==
                    $"Holiday request {holidayRequestId} approved.")
                .ToList();
            var accounts = _db.HolidayAccounts
                .Where(a => transactions
                    .Select(t => t.HolidayAccountId)
                    .Contains(a.HolidayAccountId))
                .OrderBy(a => a.UsagePeriodEnd)
                .ThenBy(a => a.EarningPeriodStart)
                .ToList();

            foreach (var account in accounts)
            {
                if (unattributedHours <= 0)
                {
                    break;
                }

                var spent = transactions
                    .Where(t => t.HolidayAccountId == account.HolidayAccountId)
                    .Sum(t => -t.Amount);
                var alreadyAttributed =
                    restorationByAccount.TryGetValue(
                        account.HolidayAccountId,
                        out var existing)
                        ? existing
                        : 0m;
                var amount = Math.Min(
                    Math.Max(0m, spent - alreadyAttributed),
                    unattributedHours);
                if (amount > 0)
                {
                    restorationByAccount[account.HolidayAccountId] =
                        alreadyAttributed + amount;
                    unattributedHours -= amount;
                }
            }
        }

        if (unattributedHours > 0)
        {
            throw new InvalidOperationException(
                $"Could not attribute {unattributedHours} restored hours for holiday request {holidayRequestId} to its accounts.");
        }

        foreach (var restoration in restorationByAccount)
        {
            var account = _db.HolidayAccounts.FirstOrDefault(a =>
                a.HolidayAccountId == restoration.Key);
            if (account == null)
            {
                throw new InvalidOperationException(
                    $"Holiday account {restoration.Key} for request {holidayRequestId} was not found.");
            }

            account.Balance += restoration.Value;
            account.TakenInCurrentPeriod = Math.Max(
                0m,
                account.TakenInCurrentPeriod - restoration.Value);
            await _db.UpdateAsync(account);
            await _db.InsertAsync(new HolidayAccountTransaction
            {
                HolidayAccountId = account.HolidayAccountId,
                TransactionType = HolidayTransactionType.Adjustment,
                Amount = restoration.Value,
                TransactionDate = transactionDate,
                Description =
                    $"Holiday obstacle {obstacle.HolidayObstacleId} restored hours from request {holidayRequestId}."
            });
        }
    }
}
