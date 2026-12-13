
using System.IdentityModel.Tokens.Jwt;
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

    [HttpPost("bootstrap-accounting")]
    public ActionResult BootstrapAccounting(
        BootstrapAccountingRequest request)
    {
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(request.Username) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new
            {
                Message = "Username and password are required."
            });
        }

        if (request.Password.Length < 12)
        {
            return BadRequest(new
            {
                Message = "Password must contain at least 12 characters."
            });
        }

        if (_db.UserAccounts.Any())
        {
            return Conflict(new
            {
                Message = "An account already exists. Bootstrap is disabled."
            });
        }

        var employeeExists = _db.Employees.Any(
            employee => employee.EmployeeId == request.EmployeeId);

        if (!employeeExists)
        {
            return BadRequest(new
            {
                Message = "The specified employee does not exist."
            });
        }

        var username = request.Username.Trim();

        if (username.Length > 450)
        {
            return BadRequest(new
            {
                Message = "Username is too long."
            });
        }

        var user = new UserAccount
        {
            EmployeeId = request.EmployeeId,
            Username = username,
            Role = "Accounting"
        };

        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            request.Password);

        _db.Insert(user);

        return Ok(new
        {
            Message = "Accounting account created successfully.",
            user.UserAccountId,
            user.EmployeeId,
            user.Username,
            user.Role
        });
    }

    [HttpPost("reset-accounting-password")]
    public ActionResult ResetAccountingPassword(LoginRequest request)
    {
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new
            {
                Message = "Password is required."
            });
        }

        if (request.Password.Length < 12)
        {
            return BadRequest(new
            {
                Message = "Password must contain at least 12 characters."
            });
        }

        var user = _db.UserAccounts.FirstOrDefault(
            u => u.Username == "accounting" && u.Role == "Accounting");

        if (user is null)
        {
            return NotFound(new
            {
                Message = "Accounting account was not found."
            });
        }

        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            request.Password);

        _db.Update(user);

        return Ok(new
        {
            Message = "Accounting password updated successfully."
        });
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
