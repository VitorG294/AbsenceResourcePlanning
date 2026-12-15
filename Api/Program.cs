
using System.Text;
using Api;
using Infrastructure.Data;
using Infrastructure.Entities;
using LinqToDB;
using LinqToDB.Data;
using LinqToDB.DataProvider.PostgreSQL;
using LinqToDB.DataProvider.SQLite;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var portValue = builder.Configuration["PORT"];
if (!string.IsNullOrWhiteSpace(portValue))
{
    if (!int.TryParse(portValue, out var port) || port is < 1 or > 65535)
    {
        throw new InvalidOperationException(
            "PORT must be a valid TCP port.");
    }

    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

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

// Keep SQLite support for integration tests.
builder.Services.AddDbContext<AbsenceResourcePlanningDbContext>(options =>
{
    if (connectionString.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase))
    {
        options.UseSqlite(connectionString);
    }
    else
    {
        options.UseNpgsql(connectionString);
    }
});

// Configure Linq2db mapping.
var mappingSchema =
    AbsenceResourcePlanningDataConnection.CreateMappingSchema();

// Configure Linq2db for the active database provider.
var dataOptions = new DataOptions()
    .UseMappingSchema(mappingSchema);

dataOptions = connectionString.StartsWith(
        "Data Source=",
        StringComparison.OrdinalIgnoreCase)
    ? dataOptions.UseSQLite(connectionString)
    : dataOptions.UsePostgreSQL(connectionString);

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
        var origins = builder.Configuration
            .GetSection("Cors:AllowedOrigins")
            .Get<string[]>();

        policy.WithOrigins(origins is { Length: > 0 }
                ? origins
                : ["http://localhost:5173"])
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// Add OpenAPI support.
builder.Services.AddOpenApi();

builder.Services.AddHostedService<HolidayProcessingHostedService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider
        .GetRequiredService<AbsenceResourcePlanningDbContext>();

    if (dbContext.Database.IsSqlite())
    {
        dbContext.Database.EnsureCreated();
    }
    else
    {
        dbContext.Database.Migrate();
    }

    if (!dbContext.HolidayRulePresets.Any())
    {
        dbContext.HolidayRulePresets.AddRange(
            new HolidayRulePreset
            {
                Name = "Ferieloven (minimum)",
                Description = "Five weeks under the Holiday Act.",
                IsActive = false
            },
            new HolidayRulePreset
            {
                Name = "Ferieloven + 6. ferieuge (KL 05.11 model)",
                Description = "Business Esbjerg five-week plus sixth-week model.",
                IsActive = true
            },
            new HolidayRulePreset
            {
                Name = "Ferieloven + feriefridage",
                Description = "Holiday Act with collective-agreement extra days.",
                IsActive = false
            },
            new HolidayRulePreset
            {
                Name = "Hourly-paid staff",
                Description = "Percentage holiday pay instead of paid time off.",
                IsActive = false
            });

        dbContext.SaveChanges();
    }

    if (!dbContext.HolidayRuleParameters.Any())
    {
        dbContext.HolidayRuleParameters.AddRange(
            new HolidayRuleParameter
            {
                Key = "weeks_1_5_days_per_month",
                DecimalValue = 2.08m,
                EffectiveFrom = new DateOnly(2020, 9, 1)
            },
            new HolidayRuleParameter
            {
                Key = "week_6_hours_per_month",
                DecimalValue = 3.083m,
                EffectiveFrom = new DateOnly(2020, 1, 1)
            },
            new HolidayRuleParameter
            {
                Key = "week_6_enabled",
                DecimalValue = 1m,
                EffectiveFrom = new DateOnly(2020, 1, 1)
            },
            new HolidayRuleParameter
            {
                Key = "full_time_hours_per_week",
                DecimalValue = 37m,
                EffectiveFrom = new DateOnly(2020, 1, 1)
            },
            new HolidayRuleParameter
            {
                Key = "holiday_supplement_base_percent",
                DecimalValue = 1m,
                EffectiveFrom = new DateOnly(2020, 1, 1)
            },
            new HolidayRuleParameter
            {
                Key = "holiday_supplement_raised_percent",
                DecimalValue = 0.95m,
                EffectiveFrom = new DateOnly(2020, 9, 1)
            },
            new HolidayRuleParameter
            {
                Key = "holiday_supplement_raised_percent",
                DecimalValue = 1.48m,
                EffectiveFrom = new DateOnly(2024, 5, 1)
            },
            new HolidayRuleParameter
            {
                Key = "weeks_1_5_payout_percent",
                DecimalValue = 12.5m,
                EffectiveFrom = new DateOnly(2020, 9, 1)
            },
            new HolidayRuleParameter
            {
                Key = "week_6_payout_percent",
                DecimalValue = 2.5m,
                EffectiveFrom = new DateOnly(2020, 1, 1)
            },
            new HolidayRuleParameter
            {
                Key = "main_holiday_working_days",
                DecimalValue = 15m,
                EffectiveFrom = new DateOnly(2020, 9, 1)
            },
            new HolidayRuleParameter
            {
                Key = "main_holiday_notice_months",
                DecimalValue = 3m,
                EffectiveFrom = new DateOnly(2020, 9, 1)
            },
            new HolidayRuleParameter
            {
                Key = "other_holiday_notice_months",
                DecimalValue = 1m,
                EffectiveFrom = new DateOnly(2020, 9, 1)
            },
            new HolidayRuleParameter
            {
                Key = "weeks_1_5_transfer_deadline_month",
                DecimalValue = 12m,
                EffectiveFrom = new DateOnly(2020, 9, 1)
            },
            new HolidayRuleParameter
            {
                Key = "weeks_1_5_transfer_deadline_day",
                DecimalValue = 31m,
                EffectiveFrom = new DateOnly(2020, 9, 1)
            },
            new HolidayRuleParameter
            {
                Key = "week_6_transfer_deadline_month",
                DecimalValue = 9m,
                EffectiveFrom = new DateOnly(2020, 9, 1)
            },
            new HolidayRuleParameter
            {
                Key = "week_6_transfer_deadline_day",
                DecimalValue = 30m,
                EffectiveFrom = new DateOnly(2020, 9, 1)
            });

        dbContext.SaveChanges();
    }

    SeedDanishPublicHolidays(dbContext);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseHttpsRedirection();
}
else
{
    app.UseDefaultFiles();
    app.UseStaticFiles();
}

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

app.MapGet("/health", () => Results.Ok(new { Status = "ok" }))
    .WithName("Health");

if (!app.Environment.IsDevelopment())
{
    app.MapFallback(async context =>
    {
        if ((!HttpMethods.IsGet(context.Request.Method)
                && !HttpMethods.IsHead(context.Request.Method))
            || context.Request.Path.StartsWithSegments("/api")
            || context.Request.Path.StartsWithSegments("/database-test")
            || context.Request.Path.StartsWithSegments("/health")
            || context.Request.Path.StartsWithSegments("/openapi")
            || Path.HasExtension(context.Request.Path.Value ?? string.Empty))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        var webRootPath = app.Environment.WebRootPath
            ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot");
        var indexPath = Path.Combine(webRootPath, "index.html");

        if (!File.Exists(indexPath))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.SendFileAsync(indexPath);
    });
}

app.Run();

static void SeedDanishPublicHolidays(
    AbsenceResourcePlanningDbContext dbContext)
{
    var firstYear = DateTime.UtcNow.Year - 1;

    for (var year = firstYear; year <= firstYear + 3; year++)
    {
        var easter = CalculateEasterSunday(year);
        var dates = new[]
        {
            new { Date = new DateOnly(year, 1, 1), Name = "Nytårsdag" },
            new { Date = easter.AddDays(-3), Name = "Skærtorsdag" },
            new { Date = easter.AddDays(-2), Name = "Langfredag" },
            new { Date = easter, Name = "Påskedag" },
            new { Date = easter.AddDays(1), Name = "2. påskedag" },
            new { Date = easter.AddDays(39), Name = "Kristi himmelfartsdag" },
            new { Date = easter.AddDays(49), Name = "Pinsedag" },
            new { Date = easter.AddDays(50), Name = "2. pinsedag" },
            new { Date = new DateOnly(year, 12, 24), Name = "Juleaftensdag" },
            new { Date = new DateOnly(year, 12, 25), Name = "Juledag" },
            new { Date = new DateOnly(year, 12, 26), Name = "2. juledag" },
            new { Date = new DateOnly(year, 12, 31), Name = "Nytårsaften" }
        };

        if (year < 2024)
        {
            dates = dates
                .Append(new
                {
                    Date = easter.AddDays(26),
                    Name = "Store bededag"
                })
                .ToArray();
        }

        foreach (var holiday in dates)
        {
            if (!dbContext.NonWorkingDays.Any(d => d.Date == holiday.Date))
            {
                dbContext.NonWorkingDays.Add(new NonWorkingDay
                {
                    Date = holiday.Date,
                    Name = holiday.Name,
                    Type = new DateOnly(year, 12, 24) == holiday.Date ||
                           new DateOnly(year, 12, 31) == holiday.Date
                        ? NonWorkingDayType.CompanyDay
                        : NonWorkingDayType.PublicHoliday
                });
            }
        }
    }

    dbContext.SaveChanges();
}

static DateOnly CalculateEasterSunday(int year)
{
    var a = year % 19;
    var b = year / 100;
    var c = year % 100;
    var d = b / 4;
    var e = b % 4;
    var f = (b + 8) / 25;
    var g = (b - f + 1) / 3;
    var h = (19 * a + b - d - g + 15) % 30;
    var i = c / 4;
    var k = c % 4;
    var l = (32 + 2 * e + 2 * i - h - k) % 7;
    var m = (a + 11 * h + 22 * l) / 451;
    var month = (h + l - 7 * m + 114) / 31;
    var day = ((h + l - 7 * m + 114) % 31) + 1;

    return new DateOnly(year, month, day);
}

public partial class Program { }
