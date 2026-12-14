using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class CompleteHolidayRequirements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "EarnedInCurrentPeriod",
                table: "HolidayAccounts",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LiabilityDkk",
                table: "HolidayAccounts",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TakenInCurrentPeriod",
                table: "HolidayAccounts",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TransferredIn",
                table: "HolidayAccounts",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "EmploymentEndReason",
                table: "Employees",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "HolidayObstacles",
                columns: table => new
                {
                    HolidayObstacleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HolidayRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Type = table.Column<int>(type: "int", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DocumentationRequired = table.Column<bool>(type: "bit", nullable: false),
                    DocumentationProvided = table.Column<bool>(type: "bit", nullable: false),
                    ReplacementDaysPreserved = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    ReplacementHoursPreserved = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HolidayObstacles", x => x.HolidayObstacleId);
                });

            migrationBuilder.CreateTable(
                name: "HolidayPayouts",
                columns: table => new
                {
                    HolidayPayoutId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountType = table.Column<int>(type: "int", nullable: false),
                    Trigger = table.Column<int>(type: "int", nullable: false),
                    BalanceAtTrigger = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    AmountDkk = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PercentageUsed = table.Column<decimal>(type: "decimal(10,4)", precision: 10, scale: 4, nullable: false),
                    TriggerDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    PaidDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Note = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Destination = table.Column<int>(type: "int", nullable: false),
                    ReportedToFeriepengeInfo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HolidayPayouts", x => x.HolidayPayoutId);
                });

            migrationBuilder.CreateTable(
                name: "HolidayRuleParameters",
                columns: table => new
                {
                    HolidayRuleParameterId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Key = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DecimalValue = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    TextValue = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HolidayRuleParameters", x => x.HolidayRuleParameterId);
                });

            migrationBuilder.CreateTable(
                name: "HolidayRulePresets",
                columns: table => new
                {
                    HolidayRulePresetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HolidayRulePresets", x => x.HolidayRulePresetId);
                });

            migrationBuilder.CreateTable(
                name: "HolidayTransferAgreements",
                columns: table => new
                {
                    HolidayTransferAgreementId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountType = table.Column<int>(type: "int", nullable: false),
                    AgreementDate = table.Column<DateOnly>(type: "date", nullable: false),
                    FromPeriodEnd = table.Column<DateOnly>(type: "date", nullable: false),
                    TransferredAmount = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    UsedAmount = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    DocumentReference = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HolidayTransferAgreements", x => x.HolidayTransferAgreementId);
                });

            migrationBuilder.CreateTable(
                name: "SalaryHistories",
                columns: table => new
                {
                    SalaryHistoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveUntil = table.Column<DateOnly>(type: "date", nullable: true),
                    MonthlySalary = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    HolidayQualifyingSalary = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalaryHistories", x => x.SalaryHistoryId);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HolidayObstacles");

            migrationBuilder.DropTable(
                name: "HolidayPayouts");

            migrationBuilder.DropTable(
                name: "HolidayRuleParameters");

            migrationBuilder.DropTable(
                name: "HolidayRulePresets");

            migrationBuilder.DropTable(
                name: "HolidayTransferAgreements");

            migrationBuilder.DropTable(
                name: "SalaryHistories");

            migrationBuilder.DropColumn(
                name: "EarnedInCurrentPeriod",
                table: "HolidayAccounts");

            migrationBuilder.DropColumn(
                name: "LiabilityDkk",
                table: "HolidayAccounts");

            migrationBuilder.DropColumn(
                name: "TakenInCurrentPeriod",
                table: "HolidayAccounts");

            migrationBuilder.DropColumn(
                name: "TransferredIn",
                table: "HolidayAccounts");

            migrationBuilder.DropColumn(
                name: "EmploymentEndReason",
                table: "Employees");
        }
    }
}
