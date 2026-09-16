using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FH.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddedOpenDateForAccounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DateOpened",
                table: "FinanceAccounts",
                type: "datetime(6)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DateOpened",
                table: "FinanceAccounts");
        }
    }
}
