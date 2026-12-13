
using Infrastructure.Data;
using LinqToDB;
using LinqToDB.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Database connection string is missing.");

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
