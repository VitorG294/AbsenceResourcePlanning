using Api.Dtos;
using Infrastructure.Data;
using Infrastructure.Entities;
using LinqToDB;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/non-working-days")]
[Authorize(Policy = "Accounting")]
public class NonWorkingDaysController : ControllerBase
{
    private readonly AbsenceResourcePlanningDataConnection _db;

    public NonWorkingDaysController(
        AbsenceResourcePlanningDataConnection db)
    {
        _db = db;
    }

    [HttpGet]
    public ActionResult<IEnumerable<NonWorkingDay>> Get()
    {
        return Ok(_db.NonWorkingDays
            .OrderBy(d => d.Date)
            .ToList());
    }

    [HttpPost]
    public async Task<ActionResult<NonWorkingDay>> Create(
        NonWorkingDayRequest request)
    {
        if (_db.NonWorkingDays.Any(d => d.Date == request.Date))
        {
            return Conflict("This date is already configured as non-working.");
        }

        var day = new NonWorkingDay
        {
            Date = request.Date,
            Name = request.Name,
            Type = request.Type
        };

        await _db.InsertAsync(day);
        return Created($"/api/non-working-days", day);
    }
}
