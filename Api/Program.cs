using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Register the database context.
builder.Services.AddDbContext<AbsenceResourcePlanningDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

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

// Test the database connection.
app.MapGet("/database-test", async (
        AbsenceResourcePlanningDbContext dbContext) =>
    {
        var canConnect = await dbContext.Database.CanConnectAsync();

        return Results.Ok(new
        {
            DatabaseConnected = canConnect
        });
    })
    .WithName("DatabaseTest");

app.Run();

public partial class Program { }