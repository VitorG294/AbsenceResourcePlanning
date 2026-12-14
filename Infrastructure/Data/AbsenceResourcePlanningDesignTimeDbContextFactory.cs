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
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=AbsenceResourcePlanning";

        var options = new DbContextOptionsBuilder<
                AbsenceResourcePlanningDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new AbsenceResourcePlanningDbContext(options);
    }
}
