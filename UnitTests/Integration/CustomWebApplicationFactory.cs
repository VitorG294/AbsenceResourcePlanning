using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace UnitTests.Integration;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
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
            var settings = configuration.Build();

            var connectionString =
                settings.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Database connection string is missing.");

            var sqlConnectionString =
                new SqlConnectionStringBuilder(connectionString)
                {
                    InitialCatalog = "AbsenceResourcePlanningTests"
                };

            configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] =
                        sqlConnectionString.ConnectionString,

                    ["Jwt:Key"] =
                        "unit-test-jwt-signing-key-that-is-at-least-32-bytes-long",

                    ["Jwt:Issuer"] = "AbsenceResourcePlanning",

                    ["Jwt:Audience"] =
                        "AbsenceResourcePlanningClient"
                });
        });
    }
}