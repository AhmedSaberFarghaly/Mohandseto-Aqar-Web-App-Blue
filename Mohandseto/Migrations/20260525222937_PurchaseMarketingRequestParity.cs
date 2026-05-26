using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mohandseto.Migrations
{
    /// <inheritdoc />
    public partial class PurchaseMarketingRequestParity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Address",
                table: "Marketing",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "Marketing",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "PlotNumber",
                table: "Marketing",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Price",
                table: "Marketing",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Rooms",
                table: "Marketing",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Target",
                table: "Marketing",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TypeOfAqar",
                table: "Marketing",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "Marketing",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PurchaseRequestInterests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PurchaseRequestId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchaseRequestInterests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PurchaseRequestInterests_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PurchaseRequestInterests_PurchaseRequests_PurchaseRequestId",
                        column: x => x.PurchaseRequestId,
                        principalTable: "PurchaseRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseRequestInterests_PurchaseRequestId_UserId",
                table: "PurchaseRequestInterests",
                columns: new[] { "PurchaseRequestId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseRequestInterests_UserId",
                table: "PurchaseRequestInterests",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PurchaseRequestInterests");

            migrationBuilder.DropColumn(
                name: "Address",
                table: "Marketing");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "Marketing");

            migrationBuilder.DropColumn(
                name: "PlotNumber",
                table: "Marketing");

            migrationBuilder.DropColumn(
                name: "Price",
                table: "Marketing");

            migrationBuilder.DropColumn(
                name: "Rooms",
                table: "Marketing");

            migrationBuilder.DropColumn(
                name: "Target",
                table: "Marketing");

            migrationBuilder.DropColumn(
                name: "TypeOfAqar",
                table: "Marketing");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "Marketing");
        }
    }
}
