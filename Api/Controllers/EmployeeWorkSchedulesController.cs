using Api.Dtos;
using Infrastructure.Data;
using Infrastructure.Entities;
using LinqToDB;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/work-schedules")]
[Authorize(Policy = "Accounting")]
public class EmployeeWorkSchedulesController : ControllerBase
{
    private readonly AbsenceResourcePlanningDataConnection _db;

    public EmployeeWorkSchedulesController(
        AbsenceResourcePlanningDataConnection db)
    {
        _db = db;
    }

    [HttpGet("employee/{employeeId:guid}")]
    public ActionResult<IEnumerable<EmployeeWorkSchedule>> Get(Guid employeeId)
    {
        return Ok(_db.EmployeeWorkSchedules
            .Where(s => s.EmployeeId == employeeId)
            .OrderBy(s => s.DayOfWeek)
            .ThenBy(s => s.EffectiveFrom)
            .ToList());
    }

    [HttpPost]
    public async Task<ActionResult<EmployeeWorkSchedule>> Create(
        EmployeeWorkScheduleRequest request)
    {
        if (!_db.Employees.Any(e => e.EmployeeId == request.EmployeeId))
        {
            return NotFound("The employee does not exist.");
        }

        if (request.EffectiveUntil.HasValue &&
            request.EffectiveUntil.Value < request.EffectiveFrom)
        {
            return BadRequest("EffectiveUntil cannot precede EffectiveFrom.");
        }

        var hasOverlap = _db.EmployeeWorkSchedules
            .Any(s =>
                s.EmployeeId == request.EmployeeId &&
                s.DayOfWeek == request.DayOfWeek &&
                s.EffectiveFrom <= (request.EffectiveUntil ?? DateOnly.MaxValue) &&
                (s.EffectiveUntil == null ||
                 s.EffectiveUntil >= request.EffectiveFrom));

        if (hasOverlap)
        {
            return Conflict("An active schedule already overlaps this weekday.");
        }

        var schedule = new EmployeeWorkSchedule
        {
            EmployeeId = request.EmployeeId,
            DayOfWeek = request.DayOfWeek,
            WorkingHours = request.WorkingHours,
            EffectiveFrom = request.EffectiveFrom,
            EffectiveUntil = request.EffectiveUntil
        };

        await _db.InsertAsync(schedule);
        return Created($"/api/work-schedules/employee/{schedule.EmployeeId}", schedule);
    }
}
