using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mohandseto.Migrations
{
    /// <inheritdoc />
    public partial class v10 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Aqars_OurParteners_PartnerId",
                table: "Aqars");

            migrationBuilder.AlterColumn<int>(
                name: "PartnerId",
                table: "Aqars",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddForeignKey(
                name: "FK_Aqars_OurParteners_PartnerId",
                table: "Aqars",
                column: "PartnerId",
                principalTable: "OurParteners",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Aqars_OurParteners_PartnerId",
                table: "Aqars");

            migrationBuilder.AlterColumn<int>(
                name: "PartnerId",
                table: "Aqars",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Aqars_OurParteners_PartnerId",
                table: "Aqars",
                column: "PartnerId",
                principalTable: "OurParteners",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);
        }
    }
}
