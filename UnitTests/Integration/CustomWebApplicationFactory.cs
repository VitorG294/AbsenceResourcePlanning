using Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace UnitTests.Integration;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var databaseName = Guid.NewGuid().ToString();

        builder.ConfigureServices(services =>
        {
            // Remove the original database context registrations.
            services.RemoveAll<AbsenceResourcePlanningDbContext>();
            services.RemoveAll<DbContextOptions<AbsenceResourcePlanningDbContext>>();
            services.RemoveAll<DbContextOptions>();

            // Remove the original SQL Server provider configuration.
            services.RemoveAll<
                IDbContextOptionsConfiguration<AbsenceResourcePlanningDbContext>>();

            // Use the same in-memory database for every request.
            services.AddDbContext<AbsenceResourcePlanningDbContext>(options =>
            {
                options.UseInMemoryDatabase(databaseName);
            });
        });
    }
}