using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DistroFlow.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRetailerOrderLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "OrderLinkCreatedAtUtc",
                table: "Retailers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OrderLinkTokenHash",
                table: "Retailers",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Retailers_OrderLinkTokenHash",
                table: "Retailers",
                column: "OrderLinkTokenHash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Retailers_OrderLinkTokenHash",
                table: "Retailers");

            migrationBuilder.DropColumn(
                name: "OrderLinkCreatedAtUtc",
                table: "Retailers");

            migrationBuilder.DropColumn(
                name: "OrderLinkTokenHash",
                table: "Retailers");
        }
    }
}
