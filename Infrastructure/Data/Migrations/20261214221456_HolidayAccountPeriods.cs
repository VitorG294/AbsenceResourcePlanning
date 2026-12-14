using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class HolidayAccountPeriods : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_HolidayAccounts_EmployeeId",
                table: "HolidayAccounts");

            migrationBuilder.CreateIndex(
                name: "IX_HolidayAccounts_EmployeeId_AccountType_EarningPeriodStart",
                table: "HolidayAccounts",
                columns: new[] { "EmployeeId", "AccountType", "EarningPeriodStart" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_HolidayAccounts_EmployeeId_AccountType_EarningPeriodStart",
                table: "HolidayAccounts");

            migrationBuilder.CreateIndex(
                name: "IX_HolidayAccounts_EmployeeId",
                table: "HolidayAccounts",
                column: "EmployeeId");
        }
    }
}
