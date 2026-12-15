
using System.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using System.Security.Claims;
using System.Text;
using Api.Dtos;
using Infrastructure.Data;
using Infrastructure.Entities;
using LinqToDB;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AbsenceResourcePlanningDataConnection _db;
    private readonly PasswordHasher<UserAccount> _passwordHasher;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    public AuthController(
        AbsenceResourcePlanningDataConnection db,
        PasswordHasher<UserAccount> passwordHasher,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _configuration = configuration;
        _environment = environment;
    }

    [HttpGet("bootstrap-status")]
    public ActionResult BootstrapStatus()
    {
        Response.Headers["Cache-Control"] = "no-store";

        var canBootstrap =
            (_environment.IsDevelopment() || HasConfiguredBootstrapToken()) &&
            !_db.UserAccounts.Any();

        return Ok(new { canBootstrap });
    }

    [HttpPost("bootstrap-accounting")]
    public ActionResult BootstrapAccounting(
        BootstrapAccountingRequest request)
    {
        if (!_environment.IsDevelopment() && !HasValidBootstrapToken())
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(request.FirstName) ||
            string.IsNullOrWhiteSpace(request.LastName) ||
            string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Username) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new
            {
                Message = "All employee and account fields are required."
            });
        }

        if (request.Password.Length < 12)
        {
            return BadRequest(new
            {
                Message = "Password must contain at least 12 characters."
            });
        }

        if (request.EmploymentStartDate == default)
        {
            return BadRequest(new
            {
                Message = "Employment start date is required."
            });
        }

        var username = request.Username.Trim();
        var email = request.Email.Trim();

        if (username.Length > 450)
        {
            return BadRequest(new
            {
                Message = "Username is too long."
            });
        }

        var employee = new Employee
        {
            EmployeeId = Guid.NewGuid(),
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = email,
            EmploymentStartDate = request.EmploymentStartDate,
            EmploymentEndDate = null,
            IsHourlyPaid = request.IsHourlyPaid
        };

        var user = new UserAccount
        {
            EmployeeId = employee.EmployeeId,
            Username = username,
            Role = "Accounting"
        };

        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            request.Password);

        using var transaction = _db.BeginTransaction(
            IsolationLevel.Serializable);

        try
        {
            if (_db.UserAccounts.Any())
            {
                transaction.Rollback();
                return Conflict(new
                {
                    Message = "An account already exists. Bootstrap is disabled."
                });
            }

            var emailAlreadyExists = _db.Employees.Any(
                existingEmployee => existingEmployee.Email == email);

            if (emailAlreadyExists)
            {
                transaction.Rollback();
                return Conflict(new
                {
                    Message = "An employee with this email already exists."
                });
            }

            _db.Insert(employee);
            _db.Insert(user);

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }

        return Ok(new
        {
            Message = "Accounting account created successfully.",
            user.UserAccountId,
            user.EmployeeId,
            user.Username,
            user.Role
        });
    }

    private bool HasConfiguredBootstrapToken()
    {
        var token = _configuration["Bootstrap:Token"];

        return !string.IsNullOrWhiteSpace(token) &&
            Encoding.UTF8.GetByteCount(token) >= 32;
    }

    private bool HasValidBootstrapToken()
    {
        var expectedToken = _configuration["Bootstrap:Token"];
        var suppliedToken = Request.Headers["X-Bootstrap-Token"].ToString();

        if (!HasConfiguredBootstrapToken() ||
            string.IsNullOrEmpty(suppliedToken))
        {
            return false;
        }

        var expectedHash = SHA256.HashData(
            Encoding.UTF8.GetBytes(expectedToken!));
        var suppliedHash = SHA256.HashData(
            Encoding.UTF8.GetBytes(suppliedToken));

        return CryptographicOperations.FixedTimeEquals(
            expectedHash,
            suppliedHash);
    }

    [HttpPost("login")]
    public ActionResult<LoginResponse> Login(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new
            {
                Message = "Username and password are required."
            });
        }

        var username = request.Username.Trim();

        var user = _db.UserAccounts
            .FirstOrDefault(u => u.Username == username);

        if (user is null)
        {
            return Unauthorized(new
            {
                Message = "Invalid username or password."
            });
        }

        var passwordVerification = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            request.Password);

        if (passwordVerification == PasswordVerificationResult.Failed)
        {
            return Unauthorized(new
            {
                Message = "Invalid username or password."
            });
        }

        var key = _configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("JWT signing key is missing.");

        var issuer = _configuration["Jwt:Issuer"]
            ?? throw new InvalidOperationException("JWT issuer is missing.");

        var audience = _configuration["Jwt:Audience"]
            ?? throw new InvalidOperationException("JWT audience is missing.");

        var expiresAt = DateTime.UtcNow.AddHours(8);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserAccountId.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Role, user.Role),
            new("EmployeeId", user.EmployeeId.ToString())
        };

        var signingKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(key));

        var credentials = new SigningCredentials(
            signingKey,
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        var tokenString = new JwtSecurityTokenHandler()
            .WriteToken(token);

        return Ok(new LoginResponse
        {
            Token = tokenString,
            UserAccountId = user.UserAccountId,
            EmployeeId = user.EmployeeId,
            Username = user.Username,
            Role = user.Role,
            ExpiresAt = expiresAt
        });
    }
}
