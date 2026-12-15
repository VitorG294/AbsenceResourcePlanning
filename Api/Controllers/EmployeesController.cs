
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
    private readonly Microsoft.AspNetCore.Identity.PasswordHasher<UserAccount>
        _passwordHasher;

    public EmployeesController(
        AbsenceResourcePlanningDataConnection db,
        Microsoft.AspNetCore.Identity.PasswordHasher<UserAccount>
            passwordHasher)
    {
        _db = db;
        _passwordHasher = passwordHasher;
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
                IsHourlyPaid = e.IsHourlyPaid,
                EmploymentEndReason = e.EmploymentEndReason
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
                IsHourlyPaid = e.IsHourlyPaid,
                EmploymentEndReason = e.EmploymentEndReason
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
        var username = request.Username.Trim();
        var hasUsername = !string.IsNullOrEmpty(username);
        var hasPassword = !string.IsNullOrEmpty(request.Password);

        if (hasUsername != hasPassword)
        {
            return BadRequest(
                "Both a username and password are required to create an employee login.");
        }

        if (hasUsername && username.Length > 450)
        {
            return BadRequest("Username is too long.");
        }

        if (hasUsername && _db.UserAccounts.Any(
                account => account.Username == username))
        {
            return Conflict(new
            {
                Message = "A user account with this username already exists."
            });
        }

        if (request.EmploymentEndDate.HasValue &&
            request.EmploymentEndDate.Value < request.EmploymentStartDate)
        {
            return BadRequest(
                "Employment end date cannot be before the start date.");
        }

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
            IsHourlyPaid = request.IsHourlyPaid,
            EmploymentEndReason = request.EmploymentEndReason
        };

        using var transaction = _db.BeginTransaction();

        await _db.InsertAsync(employee);

        if (hasUsername)
        {
            var userAccount = new UserAccount
            {
                EmployeeId = employee.EmployeeId,
                Username = username,
                Role = "Employee"
            };
            userAccount.PasswordHash = _passwordHasher.HashPassword(
                userAccount,
                request.Password);

            await _db.InsertAsync(userAccount);
        }

        transaction.Commit();

        var response = new EmployeeResponse
        {
            EmployeeId = employee.EmployeeId,
            FirstName = employee.FirstName,
            LastName = employee.LastName,
            Email = employee.Email,
            EmploymentStartDate = employee.EmploymentStartDate,
            EmploymentEndDate = employee.EmploymentEndDate,
            IsHourlyPaid = employee.IsHourlyPaid,
            EmploymentEndReason = employee.EmploymentEndReason
        };

        return CreatedAtAction(
            nameof(GetEmployee),
            new { id = employee.EmployeeId },
            response);
    }
}
