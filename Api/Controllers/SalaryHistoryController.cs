using Api.Dtos;
using Infrastructure.Data;
using Infrastructure.Entities;
using LinqToDB;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/salary")]
[Authorize(Policy = "Accounting")]
public class SalaryHistoryController : ControllerBase
{
    private readonly AbsenceResourcePlanningDataConnection _db;

    public SalaryHistoryController(
        AbsenceResourcePlanningDataConnection db)
    {
        _db = db;
    }

    [HttpGet("employee/{employeeId:guid}")]
    public ActionResult<IEnumerable<SalaryHistory>> Get(Guid employeeId)
    {
        return Ok(_db.SalaryHistories
            .Where(s => s.EmployeeId == employeeId)
            .OrderBy(s => s.EffectiveFrom)
            .ToList());
    }

    [HttpPost]
    public async Task<ActionResult<SalaryHistory>> Create(
        SalaryHistoryRequest request)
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

        var salary = new SalaryHistory
        {
            EmployeeId = request.EmployeeId,
            EffectiveFrom = request.EffectiveFrom,
            EffectiveUntil = request.EffectiveUntil,
            MonthlySalary = request.MonthlySalary,
            HolidayQualifyingSalary = request.HolidayQualifyingSalary
        };

        await _db.InsertAsync(salary);
        return Created($"/api/salary/employee/{salary.EmployeeId}", salary);
    }
}
