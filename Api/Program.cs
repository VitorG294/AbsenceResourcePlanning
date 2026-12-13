
using System.Text;
using Infrastructure.Data;
using Infrastructure.Entities;
using LinqToDB;
using LinqToDB.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Database connection string is missing.");

// JWT configuration.
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException(
        "JWT signing key is missing. Configure it using User Secrets.");

var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("JWT issuer is missing.");

var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("JWT audience is missing.");

if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException(
        "The JWT signing key must be at least 32 bytes long.");
}

// Create the signing key with an explicit key ID.
var signingKey = new SymmetricSecurityKey(
    Encoding.UTF8.GetBytes(jwtKey))
{
    KeyId = "AbsenceResourcePlanning"
};

// Keep EF Core temporarily for the existing integration-test setup.
builder.Services.AddDbContext<AbsenceResourcePlanningDbContext>(options =>
    options.UseSqlServer(connectionString));

// Configure Linq2db mapping.
var mappingSchema =
    AbsenceResourcePlanningDataConnection.CreateMappingSchema();

// Configure Linq2db SQL Server connection.
var dataOptions = new DataOptions()
    .UseSqlServer(connectionString)
    .UseMappingSchema(mappingSchema);

// Register a Linq2db connection for each request.
builder.Services.AddScoped<AbsenceResourcePlanningDataConnection>(
    _ => new AbsenceResourcePlanningDataConnection(dataOptions));

// Configure password hashing.
builder.Services.AddScoped<
    Microsoft.AspNetCore.Identity.PasswordHasher<UserAccount>>();

// Configure JWT authentication.
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,

            ValidateAudience = true,
            ValidAudience = jwtAudience,

            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            TryAllIssuerSigningKeys = true
        };
    });

// Configure authorization policies.
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Employee", policy =>
        policy.RequireAuthenticatedUser()
            .RequireRole("Employee", "Accounting"));

    options.AddPolicy("Accounting", policy =>
        policy.RequireAuthenticatedUser()
            .RequireRole("Accounting"));
});

// Register controllers.
builder.Services.AddControllers();

// Configure CORS to allow the React frontend.
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReactApp", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// Add OpenAPI support.
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Enable CORS.
app.UseCors("AllowReactApp");

// Enable authentication and authorization.
app.UseAuthentication();
app.UseAuthorization();

// Map controller endpoints.
app.MapControllers();

// Test the database connection using Linq2db.
app.MapGet("/database-test", (
        AbsenceResourcePlanningDataConnection db) =>
    {
        var employeeCount = db.Employees.Count();

        return Results.Ok(new
        {
            DatabaseConnected = true,
            EmployeeCount = employeeCount
        });
    })
    .WithName("DatabaseTest");

app.Run();

public partial class Program { }
