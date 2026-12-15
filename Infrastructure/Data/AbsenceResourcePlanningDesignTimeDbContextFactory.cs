using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Infrastructure.Data;

public sealed class AbsenceResourcePlanningDesignTimeDbContextFactory
    : IDesignTimeDbContextFactory<AbsenceResourcePlanningDbContext>
{
    public AbsenceResourcePlanningDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable(
                "ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Database=AbsenceResourcePlanning;Username=postgres;Password=postgres";

        var options = new DbContextOptionsBuilder<
                AbsenceResourcePlanningDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new AbsenceResourcePlanningDbContext(options);
    }
}
