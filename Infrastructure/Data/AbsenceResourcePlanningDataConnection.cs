
using Infrastructure.Entities;
using LinqToDB;
using LinqToDB.Data;
using LinqToDB.Mapping;

namespace Infrastructure.Data;

public class AbsenceResourcePlanningDataConnection : DataConnection
{
    public AbsenceResourcePlanningDataConnection(DataOptions options)
        : base(options)
    {
    }

    public ITable<Employee> Employees => this.GetTable<Employee>();
    public ITable<EmployeeWorkSchedule> EmployeeWorkSchedules => this.GetTable<EmployeeWorkSchedule>();
    public ITable<HolidayAccount> HolidayAccounts => this.GetTable<HolidayAccount>();
    public ITable<HolidayAccountTransaction> HolidayAccountTransactions => this.GetTable<HolidayAccountTransaction>();
    public ITable<HolidayRequest> HolidayRequests => this.GetTable<HolidayRequest>();
    public ITable<HolidayRequestDay> HolidayRequestDays => this.GetTable<HolidayRequestDay>();
    public ITable<NonWorkingDay> NonWorkingDays => this.GetTable<NonWorkingDay>();
    public ITable<UserAccount> UserAccounts => this.GetTable<UserAccount>();
    public ITable<SalaryHistory> SalaryHistories => this.GetTable<SalaryHistory>();
    public ITable<HolidayRuleParameter> HolidayRuleParameters => this.GetTable<HolidayRuleParameter>();
    public ITable<HolidayRulePreset> HolidayRulePresets => this.GetTable<HolidayRulePreset>();
    public ITable<HolidayTransferAgreement> HolidayTransferAgreements => this.GetTable<HolidayTransferAgreement>();
    public ITable<HolidayObstacle> HolidayObstacles => this.GetTable<HolidayObstacle>();
    public ITable<HolidayPayout> HolidayPayouts => this.GetTable<HolidayPayout>();

    public static MappingSchema CreateMappingSchema()
    {
        var mappingSchema = new MappingSchema();
        var builder = new FluentMappingBuilder(mappingSchema);

        builder.Entity<Employee>().HasTableName("Employees").HasSchemaName("dbo").HasPrimaryKey(e => e.EmployeeId);
        builder.Entity<EmployeeWorkSchedule>().HasTableName("EmployeeWorkSchedules").HasSchemaName("dbo").HasPrimaryKey(s => s.EmployeeWorkScheduleId);
        builder.Entity<HolidayAccount>().HasTableName("HolidayAccounts").HasSchemaName("dbo").HasPrimaryKey(a => a.HolidayAccountId);
        builder.Entity<HolidayAccountTransaction>().HasTableName("HolidayAccountTransactions").HasSchemaName("dbo").HasPrimaryKey(t => t.HolidayAccountTransactionId);
        builder.Entity<HolidayRequest>().HasTableName("HolidayRequests").HasSchemaName("dbo").HasPrimaryKey(r => r.HolidayRequestId);
        builder.Entity<HolidayRequestDay>().HasTableName("HolidayRequestDays").HasSchemaName("dbo").HasPrimaryKey(d => d.HolidayRequestDayId);
        builder.Entity<NonWorkingDay>().HasTableName("NonWorkingDays").HasSchemaName("dbo").HasPrimaryKey(d => d.NonWorkingDayId);
        builder.Entity<UserAccount>().HasTableName("UserAccounts").HasSchemaName("dbo").HasPrimaryKey(u => u.UserAccountId);
        builder.Entity<SalaryHistory>().HasTableName("SalaryHistories").HasSchemaName("dbo").HasPrimaryKey(s => s.SalaryHistoryId);
        builder.Entity<HolidayRuleParameter>().HasTableName("HolidayRuleParameters").HasSchemaName("dbo").HasPrimaryKey(p => p.HolidayRuleParameterId);
        builder.Entity<HolidayRulePreset>().HasTableName("HolidayRulePresets").HasSchemaName("dbo").HasPrimaryKey(p => p.HolidayRulePresetId);
        builder.Entity<HolidayTransferAgreement>().HasTableName("HolidayTransferAgreements").HasSchemaName("dbo").HasPrimaryKey(a => a.HolidayTransferAgreementId);
        builder.Entity<HolidayObstacle>().HasTableName("HolidayObstacles").HasSchemaName("dbo").HasPrimaryKey(o => o.HolidayObstacleId);
        builder.Entity<HolidayPayout>().HasTableName("HolidayPayouts").HasSchemaName("dbo").HasPrimaryKey(p => p.HolidayPayoutId);

        builder.Build();
        return mappingSchema;
    }
}
