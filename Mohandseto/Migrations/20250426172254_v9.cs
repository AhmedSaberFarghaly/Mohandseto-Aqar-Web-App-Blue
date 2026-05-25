using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mohandseto.Migrations
{
    /// <inheritdoc />
    public partial class v9 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PartnerId",
                table: "Aqars",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "OurParteners",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CompanyName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CompanyDescription = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    BeginingContract = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndingContract = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Phone = table.Column<int>(type: "int", nullable: false),
                    delete = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OurParteners", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Aqars_PartnerId",
                table: "Aqars",
                column: "PartnerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Aqars_OurParteners_PartnerId",
                table: "Aqars",
                column: "PartnerId",
                principalTable: "OurParteners",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Aqars_OurParteners_PartnerId",
                table: "Aqars");

            migrationBuilder.DropTable(
                name: "OurParteners");

            migrationBuilder.DropIndex(
                name: "IX_Aqars_PartnerId",
                table: "Aqars");

            migrationBuilder.DropColumn(
                name: "PartnerId",
                table: "Aqars");
        }
    }
}
