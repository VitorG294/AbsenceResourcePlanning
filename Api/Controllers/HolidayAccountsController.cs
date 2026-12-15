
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
public class HolidayAccountsController : ControllerBase
{
    private readonly AbsenceResourcePlanningDataConnection _db;

    public HolidayAccountsController(
        AbsenceResourcePlanningDataConnection db)
    {
        _db = db;
    }

    // GET: api/holidayaccounts/employee/{employeeId}
    [HttpGet("employee/{employeeId:guid}")]
    public ActionResult<IEnumerable<HolidayAccount>>
        GetEmployeeHolidayAccounts(Guid employeeId)
    {
        // Employees may only view their own accounts.
        // Accounting users may view any employee's accounts.
        var isAccounting = User.IsInRole("Accounting");

        var authenticatedEmployeeId =
            User.FindFirst("EmployeeId")?.Value;

        if (!isAccounting &&
            authenticatedEmployeeId != employeeId.ToString())
        {
            return Forbid();
        }

        var employeeExists = _db.Employees
            .Any(e => e.EmployeeId == employeeId);

        if (!employeeExists)
        {
            return NotFound("The employee does not exist.");
        }

        var accounts = _db.HolidayAccounts
            .Where(a => a.EmployeeId == employeeId)
            .ToList();

        return Ok(accounts);
    }

    // POST: api/holidayaccounts
    [HttpPost]
    [Authorize(Policy = "Accounting")]
    public async Task<ActionResult<HolidayAccount>> CreateHolidayAccount(
        CreateHolidayAccountRequest request)
    {
        if (request.Balance < 0)
        {
            return BadRequest(
                "The initial holiday balance cannot be negative.");
        }

        if (request.EarningPeriodStart > request.EarningPeriodEnd ||
            request.UsagePeriodStart > request.UsagePeriodEnd)
        {
            return BadRequest(
                "The start of a period cannot be after its end.");
        }

        var employeeExists = _db.Employees
            .Any(e => e.EmployeeId == request.EmployeeId);

        if (!employeeExists)
        {
            return NotFound("The employee does not exist.");
        }

        var accountExists = _db.HolidayAccounts
            .Any(a =>
                a.EmployeeId == request.EmployeeId &&
                a.AccountType == request.AccountType &&
                a.EarningPeriodStart == request.EarningPeriodStart);

        if (accountExists)
        {
            return Conflict(
                "The employee already has an account for this earning period.");
        }

        var account = new HolidayAccount
        {
            EmployeeId = request.EmployeeId,
            AccountType = request.AccountType,
            Balance = request.Balance,
            EarningPeriodStart = request.EarningPeriodStart,
            EarningPeriodEnd = request.EarningPeriodEnd,
            UsagePeriodStart = request.UsagePeriodStart,
            UsagePeriodEnd = request.UsagePeriodEnd
        };

        await _db.InsertAsync(account);

        return Created(
            $"/api/holidayaccounts/employee/{account.EmployeeId}",
            account);
    }
}
