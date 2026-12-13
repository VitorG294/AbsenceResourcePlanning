
using Api.Dtos;
using Infrastructure.Data;
using Infrastructure.Entities;
using LinqToDB;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "Accounting")]
public class EmployeesController : ControllerBase
{
    private readonly AbsenceResourcePlanningDataConnection _db;

    public EmployeesController(
        AbsenceResourcePlanningDataConnection db)
    {
        _db = db;
    }

    // GET: api/employees
    [HttpGet]
    public ActionResult<IEnumerable<EmployeeResponse>> GetEmployees()
    {
        var employees = _db.Employees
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
            .ToList();

        return Ok(employees);
    }

    // GET: api/employees/{id}
    [HttpGet("{id:guid}")]
    public ActionResult<EmployeeResponse> GetEmployee(Guid id)
    {
        var employee = _db.Employees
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
            .FirstOrDefault();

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
        var emailAlreadyExists = _db.Employees
            .Any(e => e.Email == request.Email);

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

        await _db.InsertAsync(employee);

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
