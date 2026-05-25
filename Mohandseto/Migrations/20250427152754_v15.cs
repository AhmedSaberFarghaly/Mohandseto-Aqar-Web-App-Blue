using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mohandseto.Migrations
{
    /// <inheritdoc />
    public partial class v15 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Aqars_OfferType_OfferType",
                table: "Aqars");

            migrationBuilder.DropForeignKey(
                name: "FK_Aqars_Parteners_PartnerId",
                table: "Aqars");

            migrationBuilder.DropForeignKey(
                name: "FK_Aqars_TypesOfAqar_Type",
                table: "Aqars");

            migrationBuilder.DropForeignKey(
                name: "FK_Aqars_states_State",
                table: "Aqars");

            migrationBuilder.AlterColumn<int>(
                name: "Type",
                table: "Aqars",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "State",
                table: "Aqars",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "PartnerId",
                table: "Aqars",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "OfferType",
                table: "Aqars",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "EndPrice",
                table: "Aqars",
                type: "int",
                nullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Aqars_OfferType_OfferType",
                table: "Aqars",
                column: "OfferType",
                principalTable: "OfferType",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Aqars_Parteners_PartnerId",
                table: "Aqars",
                column: "PartnerId",
                principalTable: "Parteners",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Aqars_TypesOfAqar_Type",
                table: "Aqars",
                column: "Type",
                principalTable: "TypesOfAqar",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Aqars_states_State",
                table: "Aqars",
                column: "State",
                principalTable: "states",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Aqars_OfferType_OfferType",
                table: "Aqars");

            migrationBuilder.DropForeignKey(
                name: "FK_Aqars_Parteners_PartnerId",
                table: "Aqars");

            migrationBuilder.DropForeignKey(
                name: "FK_Aqars_TypesOfAqar_Type",
                table: "Aqars");

            migrationBuilder.DropForeignKey(
                name: "FK_Aqars_states_State",
                table: "Aqars");

            migrationBuilder.DropColumn(
                name: "EndPrice",
                table: "Aqars");

            migrationBuilder.AlterColumn<int>(
                name: "Type",
                table: "Aqars",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "State",
                table: "Aqars",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "PartnerId",
                table: "Aqars",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "OfferType",
                table: "Aqars",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Aqars_OfferType_OfferType",
                table: "Aqars",
                column: "OfferType",
                principalTable: "OfferType",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);

            migrationBuilder.AddForeignKey(
                name: "FK_Aqars_Parteners_PartnerId",
                table: "Aqars",
                column: "PartnerId",
                principalTable: "Parteners",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);

            migrationBuilder.AddForeignKey(
                name: "FK_Aqars_TypesOfAqar_Type",
                table: "Aqars",
                column: "Type",
                principalTable: "TypesOfAqar",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);

            migrationBuilder.AddForeignKey(
                name: "FK_Aqars_states_State",
                table: "Aqars",
                column: "State",
                principalTable: "states",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);
        }
    }
}
