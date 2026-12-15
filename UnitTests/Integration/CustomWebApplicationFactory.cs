using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Infrastructure.Data;
using LinqToDB;
using LinqToDB.Data;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using LinqToDB.DataProvider.SQLite;

namespace UnitTests.Integration;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _environment;
    private readonly string? _bootstrapToken;
    private readonly string _databasePath =
        Path.Combine(
            Path.GetTempPath(),
            $"absence-resource-planning-tests-{Guid.NewGuid():N}.db");

    private string ConnectionString =>
        $"Data Source={_databasePath};Foreign Keys=True";

    public CustomWebApplicationFactory()
        : this("Development", null)
    {
    }

    internal CustomWebApplicationFactory(
        string environment = "Development",
        string? bootstrapToken = null)
    {
        _environment = environment;
        _bootstrapToken = bootstrapToken;

        var options = new DbContextOptionsBuilder<AbsenceResourcePlanningDbContext>()
            .UseSqlite(ConnectionString)
            .Options;

        using var db = new AbsenceResourcePlanningDbContext(options);
        db.Database.EnsureCreated();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environment);
        builder.UseSetting(
            "ConnectionStrings:DefaultConnection",
            ConnectionString);
        builder.UseSetting(
            "Jwt:Key",
            "unit-test-jwt-signing-key-that-is-at-least-32-bytes-long");
        builder.UseSetting(
            "Jwt:Issuer",
            "AbsenceResourcePlanning");
        builder.UseSetting(
            "Jwt:Audience",
            "AbsenceResourcePlanningClient");

        builder.ConfigureLogging(logging =>
        {
            logging.AddFilter(
                "Microsoft.AspNetCore.Authentication",
                LogLevel.Debug);

            logging.AddFilter(
                "Microsoft.IdentityModel",
                LogLevel.Debug);
        });

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] =
                        ConnectionString,

                    ["Jwt:Key"] =
                        "unit-test-jwt-signing-key-that-is-at-least-32-bytes-long",

                    ["Jwt:Issuer"] = "AbsenceResourcePlanning",

                    ["Jwt:Audience"] =
                        "AbsenceResourcePlanningClient",

                    ["Bootstrap:Token"] = _bootstrapToken
                });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<AbsenceResourcePlanningDbContext>();
            services.RemoveAll<DbContextOptions<AbsenceResourcePlanningDbContext>>();
            services.RemoveAll<AbsenceResourcePlanningDataConnection>();

            services.AddDbContext<AbsenceResourcePlanningDbContext>(options =>
                options.UseSqlite(ConnectionString));

            var mappingSchema =
                AbsenceResourcePlanningDataConnection.CreateMappingSchema();

            var dataOptions = new DataOptions()
                .UseSQLite(ConnectionString)
                .UseMappingSchema(mappingSchema);

            services.AddScoped(
                _ => new AbsenceResourcePlanningDataConnection(dataOptions));
        });
    }

}