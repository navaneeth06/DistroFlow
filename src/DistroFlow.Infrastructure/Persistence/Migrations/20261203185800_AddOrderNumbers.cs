using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DistroFlow.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderNumbers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LastOrderNumber",
                table: "Tenants",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Number",
                table: "Orders",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // Number any existing orders per distributor by placement time, then move each counter past them.
            migrationBuilder.Sql("""
                UPDATE "Orders" AS o SET "Number" = n.rn
                FROM (
                    SELECT "Id", ROW_NUMBER() OVER (PARTITION BY "TenantId" ORDER BY "PlacedAtUtc", "Id") AS rn
                    FROM "Orders"
                ) AS n
                WHERE o."Id" = n."Id";

                UPDATE "Tenants" AS t SET "LastOrderNumber" = c.last
                FROM (SELECT "TenantId", MAX("Number") AS last FROM "Orders" GROUP BY "TenantId") AS c
                WHERE t."Id" = c."TenantId";
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Orders_TenantId_Number",
                table: "Orders",
                columns: new[] { "TenantId", "Number" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Orders_TenantId_Number",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "LastOrderNumber",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "Number",
                table: "Orders");
        }
    }
}
