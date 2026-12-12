
using Api.Dtos;
using Infrastructure.Data;
using Infrastructure.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HolidayAccountsController : ControllerBase
{
    private readonly AbsenceResourcePlanningDbContext _dbContext;

    public HolidayAccountsController(
        AbsenceResourcePlanningDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // GET: api/holidayaccounts/employee/{employeeId}
    [HttpGet("employee/{employeeId:guid}")]
    public async Task<ActionResult<IEnumerable<HolidayAccount>>>
        GetEmployeeHolidayAccounts(Guid employeeId)
    {
        var employeeExists = await _dbContext.Employees
            .AnyAsync(e => e.EmployeeId == employeeId);

        if (!employeeExists)
        {
            return NotFound("The employee does not exist.");
        }

        var accounts = await _dbContext.HolidayAccounts
            .Where(a => a.EmployeeId == employeeId)
            .ToListAsync();

        return Ok(accounts);
    }

    // POST: api/holidayaccounts
    [HttpPost]
    public async Task<ActionResult<HolidayAccount>> CreateHolidayAccount(
        CreateHolidayAccountRequest request)
    {
        if (request.EarningPeriodStart > request.EarningPeriodEnd ||
            request.UsagePeriodStart > request.UsagePeriodEnd)
        {
            return BadRequest(
                "The start of a period cannot be after its end.");
        }

        var employeeExists = await _dbContext.Employees
            .AnyAsync(e => e.EmployeeId == request.EmployeeId);

        if (!employeeExists)
        {
            return NotFound("The employee does not exist.");
        }

        var accountExists = await _dbContext.HolidayAccounts
            .AnyAsync(a =>
                a.EmployeeId == request.EmployeeId &&
                a.AccountType == request.AccountType);

        if (accountExists)
        {
            return Conflict(
                "The employee already has an account of this type.");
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

        _dbContext.HolidayAccounts.Add(account);

        await _dbContext.SaveChangesAsync();

        return Created(
            $"/api/holidayaccounts/employee/{account.EmployeeId}",
            account);
    }
}
