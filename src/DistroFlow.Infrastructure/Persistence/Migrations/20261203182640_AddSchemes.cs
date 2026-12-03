using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DistroFlow.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSchemes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Schemes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    BuyQuantity = table.Column<int>(type: "integer", nullable: true),
                    FreeQuantity = table.Column<int>(type: "integer", nullable: true),
                    MinQuantity = table.Column<int>(type: "integer", nullable: true),
                    DiscountPercent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    ValidFromUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ValidToUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Schemes", x => x.Id);
                    table.CheckConstraint("CK_Schemes_TypeFields", "(\"Type\" = 'BuyXGetYFree' AND \"BuyQuantity\" >= 1 AND \"FreeQuantity\" >= 1\n    AND \"MinQuantity\" IS NULL AND \"DiscountPercent\" IS NULL)\nOR (\"Type\" = 'VolumeDiscount' AND \"MinQuantity\" >= 1\n    AND \"DiscountPercent\" > 0 AND \"DiscountPercent\" <= 100\n    AND \"BuyQuantity\" IS NULL AND \"FreeQuantity\" IS NULL)");
                    table.CheckConstraint("CK_Schemes_Validity", "\"ValidToUtc\" > \"ValidFromUtc\"");
                    table.ForeignKey(
                        name: "FK_Schemes_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Schemes_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Schemes_ProductId",
                table: "Schemes",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_Schemes_TenantId_ProductId",
                table: "Schemes",
                columns: new[] { "TenantId", "ProductId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Schemes");
        }
    }
}
