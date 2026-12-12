
using Api.Dtos;
using Infrastructure.Data;
using Infrastructure.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EmployeesController : ControllerBase
{
    private readonly AbsenceResourcePlanningDbContext _dbContext;

    public EmployeesController(
        AbsenceResourcePlanningDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // GET: api/employees
    [HttpGet]
    public async Task<ActionResult<IEnumerable<EmployeeResponse>>> GetEmployees()
    {
        var employees = await _dbContext.Employees
            .Select(e => new EmployeeResponse
            {
                EmployeeId = e.EmployeeId,
                FirstName = e.FirstName,
                LastName = e.LastName,
                Email = e.Email,
                EmploymentStartDate = e.EmploymentStartDate,
                EmploymentEndDate = e.EmploymentEndDate,
                IsHourlyPaid = e.IsHourlyPaid
            })
            .ToListAsync();

        return Ok(employees);
    }

    // GET: api/employees/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EmployeeResponse>> GetEmployee(Guid id)
    {
        var employee = await _dbContext.Employees
            .Where(e => e.EmployeeId == id)
            .Select(e => new EmployeeResponse
            {
                EmployeeId = e.EmployeeId,
                FirstName = e.FirstName,
                LastName = e.LastName,
                Email = e.Email,
                EmploymentStartDate = e.EmploymentStartDate,
                EmploymentEndDate = e.EmploymentEndDate,
                IsHourlyPaid = e.IsHourlyPaid
            })
            .FirstOrDefaultAsync();

        if (employee == null)
        {
            return NotFound();
        }

        return Ok(employee);
    }

    // POST: api/employees
    [HttpPost]
    public async Task<ActionResult<EmployeeResponse>> CreateEmployee(
        CreateEmployeeRequest request)
    {
        // Check whether the email address is already in use.
        var emailAlreadyExists = await _dbContext.Employees
            .AnyAsync(e => e.Email == request.Email);

        if (emailAlreadyExists)
        {
            return Conflict(new
            {
                Message = "An employee with this email address already exists."
            });
        }

        var employee = new Employee
        {
            EmployeeId = Guid.NewGuid(),
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = request.Email,
            EmploymentStartDate = request.EmploymentStartDate,
            EmploymentEndDate = request.EmploymentEndDate,
            IsHourlyPaid = request.IsHourlyPaid
        };

        _dbContext.Employees.Add(employee);

        await _dbContext.SaveChangesAsync();

        var response = new EmployeeResponse
        {
            EmployeeId = employee.EmployeeId,
            FirstName = employee.FirstName,
            LastName = employee.LastName,
            Email = employee.Email,
            EmploymentStartDate = employee.EmploymentStartDate,
            EmploymentEndDate = employee.EmploymentEndDate,
            IsHourlyPaid = employee.IsHourlyPaid
        };

        return CreatedAtAction(
            nameof(GetEmployee),
            new { id = employee.EmployeeId },
            response);
    }
}
