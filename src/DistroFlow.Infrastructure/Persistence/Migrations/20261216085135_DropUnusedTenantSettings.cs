using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DistroFlow.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DropUnusedTenantSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Tenants_FiscalYearStartMonth",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "CurrencyCode",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "FiscalYearStartMonth",
                table: "Tenants");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CurrencyCode",
                table: "Tenants",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "FiscalYearStartMonth",
                table: "Tenants",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Tenants_FiscalYearStartMonth",
                table: "Tenants",
                sql: "\"FiscalYearStartMonth\" BETWEEN 1 AND 12");
        }
    }
}
