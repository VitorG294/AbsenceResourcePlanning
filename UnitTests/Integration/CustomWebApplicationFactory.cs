using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace UnitTests.Integration;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Read the normal connection string.
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            var settings = configuration.Build();

            var connectionString =
                settings.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Database connection string is missing.");

            // Change only the database name.
            var sqlConnectionString =
                new SqlConnectionStringBuilder(connectionString)
                {
                    InitialCatalog = "AbsenceResourcePlanningTests"
                };

            // Override the connection string used by the API.
            configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] =
                        sqlConnectionString.ConnectionString
                });
        });
    }
}