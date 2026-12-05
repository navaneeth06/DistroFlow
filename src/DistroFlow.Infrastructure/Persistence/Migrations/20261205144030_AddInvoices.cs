using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DistroFlow.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInvoices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LastInvoiceNumber",
                table: "Tenants",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "Invoices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    RetailerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    InvoiceNumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    IssuedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DueAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Invoices", x => x.Id);
                    table.CheckConstraint("CK_Invoices_Amounts", "\"Number\" >= 1 AND \"Amount\" >= 0 AND \"DueAtUtc\" >= \"IssuedAtUtc\"");
                    table.ForeignKey(
                        name: "FK_Invoices_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Invoices_Retailers_RetailerId",
                        column: x => x.RetailerId,
                        principalTable: "Retailers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Invoices_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_OrderId",
                table: "Invoices",
                column: "OrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_RetailerId_IssuedAtUtc",
                table: "Invoices",
                columns: new[] { "RetailerId", "IssuedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_TenantId_Number",
                table: "Invoices",
                columns: new[] { "TenantId", "Number" },
                unique: true);

            // Orders dispatched before invoices existed get one now, numbered in placing order.
            // There is no dispatch time on record, so the placing time stands in for it.
            migrationBuilder.Sql("""
                INSERT INTO "Invoices" ("Id", "TenantId", "OrderId", "RetailerId", "Number", "InvoiceNumber", "Amount", "IssuedAtUtc", "DueAtUtc")
                SELECT gen_random_uuid(), o."TenantId", o."Id", o."RetailerId", n.rn,
                       t."InvoicePrefix" || '-' || LPAD(n.rn::text, 6, '0'), o."Total",
                       o."PlacedAtUtc", o."PlacedAtUtc" + make_interval(days => r."PaymentTermsDays")
                FROM (
                    SELECT "Id", ROW_NUMBER() OVER (PARTITION BY "TenantId" ORDER BY "PlacedAtUtc", "Id") AS rn
                    FROM "Orders" WHERE "Status" IN ('Dispatched', 'Delivered')
                ) AS n
                JOIN "Orders" o ON o."Id" = n."Id"
                JOIN "Tenants" t ON t."Id" = o."TenantId"
                JOIN "Retailers" r ON r."Id" = o."RetailerId";

                UPDATE "Tenants" AS t SET "LastInvoiceNumber" = c.last
                FROM (SELECT "TenantId", MAX("Number") AS last FROM "Invoices" GROUP BY "TenantId") AS c
                WHERE t."Id" = c."TenantId";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Invoices");

            migrationBuilder.DropColumn(
                name: "LastInvoiceNumber",
                table: "Tenants");
        }
    }
}
