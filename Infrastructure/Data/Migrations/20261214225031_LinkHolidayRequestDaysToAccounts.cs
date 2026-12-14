using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class LinkHolidayRequestDaysToAccounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "HolidayAccountId",
                table: "HolidayRequestDays",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_HolidayRequestDays_HolidayAccountId",
                table: "HolidayRequestDays",
                column: "HolidayAccountId");

            migrationBuilder.AddForeignKey(
                name: "FK_HolidayRequestDays_HolidayAccounts_HolidayAccountId",
                table: "HolidayRequestDays",
                column: "HolidayAccountId",
                principalTable: "HolidayAccounts",
                principalColumn: "HolidayAccountId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_HolidayRequestDays_HolidayAccounts_HolidayAccountId",
                table: "HolidayRequestDays");

            migrationBuilder.DropIndex(
                name: "IX_HolidayRequestDays_HolidayAccountId",
                table: "HolidayRequestDays");

            migrationBuilder.DropColumn(
                name: "HolidayAccountId",
                table: "HolidayRequestDays");
        }
    }
}
