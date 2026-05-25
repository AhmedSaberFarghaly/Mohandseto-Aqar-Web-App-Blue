using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Mohandseto.Migrations
{
    /// <inheritdoc />
    public partial class v3 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AqarUsers_Aqars_AqarId",
                table: "AqarUsers");

            migrationBuilder.DropForeignKey(
                name: "FK_AqarUsers_AspNetUsers_UserId",
                table: "AqarUsers");

            migrationBuilder.DropColumn(
                name: "BackId",
                table: "RegisterViewModel");

            migrationBuilder.DropColumn(
                name: "FrontId",
                table: "RegisterViewModel");

            migrationBuilder.DropColumn(
                name: "AqarId",
                table: "ApplyOfferViewModel");

            migrationBuilder.DropColumn(
                name: "Area",
                table: "ApplyOfferViewModel");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "ApplyOfferViewModel");

            migrationBuilder.DropColumn(
                name: "EndDate",
                table: "ApplyOfferViewModel");

            migrationBuilder.DropColumn(
                name: "Image1",
                table: "ApplyOfferViewModel");

            migrationBuilder.DropColumn(
                name: "Image2",
                table: "ApplyOfferViewModel");

            migrationBuilder.DropColumn(
                name: "Image3",
                table: "ApplyOfferViewModel");

            migrationBuilder.DropColumn(
                name: "Image4",
                table: "ApplyOfferViewModel");

            migrationBuilder.DropColumn(
                name: "Image5",
                table: "ApplyOfferViewModel");

            migrationBuilder.DropColumn(
                name: "PostDate",
                table: "ApplyOfferViewModel");

            migrationBuilder.DropColumn(
                name: "Record",
                table: "ApplyOfferViewModel");

            migrationBuilder.DropColumn(
                name: "Region",
                table: "ApplyOfferViewModel");

            migrationBuilder.DropColumn(
                name: "State",
                table: "ApplyOfferViewModel");

            migrationBuilder.DropColumn(
                name: "Target",
                table: "ApplyOfferViewModel");

            migrationBuilder.DropColumn(
                name: "Time",
                table: "ApplyOfferViewModel");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "ApplyOfferViewModel");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "ApplyOfferViewModel");

            migrationBuilder.RenameColumn(
                name: "Record",
                table: "Aqars",
                newName: "Image8");

            migrationBuilder.RenameColumn(
                name: "PriceOffer",
                table: "ApplyOfferViewModel",
                newName: "OfferNumber");

            migrationBuilder.RenameColumn(
                name: "Price",
                table: "ApplyOfferViewModel",
                newName: "Minprice");

            migrationBuilder.RenameColumn(
                name: "NoOfAqar",
                table: "ApplyOfferViewModel",
                newName: "AqarNo");

            migrationBuilder.AlterColumn<string>(
                name: "UserId",
                table: "AqarUsers",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "Time",
                table: "AqarUsers",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "AqarId",
                table: "AqarUsers",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "Type",
                table: "Aqars",
                type: "int",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<int>(
                name: "State",
                table: "Aqars",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "OfferType",
                table: "Aqars",
                type: "int",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Image5",
                table: "Aqars",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Image4",
                table: "Aqars",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Image3",
                table: "Aqars",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Image2",
                table: "Aqars",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Image1",
                table: "Aqars",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Image6",
                table: "Aqars",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Image7",
                table: "Aqars",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "SoftDelete",
                table: "Aqars",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "OfferType",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OfferType", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "State",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_State", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TypesOfAqar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TypesOfAqar", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "OfferType",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "بيع" },
                    { 2, "ايجار" },
                    { 3, "تقسيط" }
                });

            migrationBuilder.InsertData(
                table: "State",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "متاح" },
                    { 2, "غير متاح" }
                });

            migrationBuilder.InsertData(
                table: "TypesOfAqar",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "فيلا" },
                    { 2, "شقة" },
                    { 3, "منزل" },
                    { 4, "قطعة أرض" },
                    { 5, "محال تجارية" },
                    { 6, "مكاتب ادارية" },
                    { 7, "استوديو" },
                    { 8, "كمبوند" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Aqars_OfferType",
                table: "Aqars",
                column: "OfferType");

            migrationBuilder.CreateIndex(
                name: "IX_Aqars_State",
                table: "Aqars",
                column: "State");

            migrationBuilder.CreateIndex(
                name: "IX_Aqars_Type",
                table: "Aqars",
                column: "Type");

            migrationBuilder.AddForeignKey(
                name: "FK_Aqars_OfferType_OfferType",
                table: "Aqars",
                column: "OfferType",
                principalTable: "OfferType",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Aqars_State_State",
                table: "Aqars",
                column: "State",
                principalTable: "State",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Aqars_TypesOfAqar_Type",
                table: "Aqars",
                column: "Type",
                principalTable: "TypesOfAqar",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_AqarUsers_Aqars_AqarId",
                table: "AqarUsers",
                column: "AqarId",
                principalTable: "Aqars",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_AqarUsers_AspNetUsers_UserId",
                table: "AqarUsers",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Aqars_OfferType_OfferType",
                table: "Aqars");

            migrationBuilder.DropForeignKey(
                name: "FK_Aqars_State_State",
                table: "Aqars");

            migrationBuilder.DropForeignKey(
                name: "FK_Aqars_TypesOfAqar_Type",
                table: "Aqars");

            migrationBuilder.DropForeignKey(
                name: "FK_AqarUsers_Aqars_AqarId",
                table: "AqarUsers");

            migrationBuilder.DropForeignKey(
                name: "FK_AqarUsers_AspNetUsers_UserId",
                table: "AqarUsers");

            migrationBuilder.DropTable(
                name: "OfferType");

            migrationBuilder.DropTable(
                name: "State");

            migrationBuilder.DropTable(
                name: "TypesOfAqar");

            migrationBuilder.DropIndex(
                name: "IX_Aqars_OfferType",
                table: "Aqars");

            migrationBuilder.DropIndex(
                name: "IX_Aqars_State",
                table: "Aqars");

            migrationBuilder.DropIndex(
                name: "IX_Aqars_Type",
                table: "Aqars");

            migrationBuilder.DropColumn(
                name: "Image6",
                table: "Aqars");

            migrationBuilder.DropColumn(
                name: "Image7",
                table: "Aqars");

            migrationBuilder.DropColumn(
                name: "SoftDelete",
                table: "Aqars");

            migrationBuilder.RenameColumn(
                name: "Image8",
                table: "Aqars",
                newName: "Record");

            migrationBuilder.RenameColumn(
                name: "OfferNumber",
                table: "ApplyOfferViewModel",
                newName: "PriceOffer");

            migrationBuilder.RenameColumn(
                name: "Minprice",
                table: "ApplyOfferViewModel",
                newName: "Price");

            migrationBuilder.RenameColumn(
                name: "AqarNo",
                table: "ApplyOfferViewModel",
                newName: "NoOfAqar");

            migrationBuilder.AddColumn<string>(
                name: "BackId",
                table: "RegisterViewModel",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "FrontId",
                table: "RegisterViewModel",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "UserId",
                table: "AqarUsers",
                type: "nvarchar(450)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<DateTime>(
                name: "Time",
                table: "AqarUsers",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AlterColumn<int>(
                name: "AqarId",
                table: "AqarUsers",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<string>(
                name: "Type",
                table: "Aqars",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<string>(
                name: "State",
                table: "Aqars",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<string>(
                name: "OfferType",
                table: "Aqars",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<string>(
                name: "Image5",
                table: "Aqars",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Image4",
                table: "Aqars",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Image3",
                table: "Aqars",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Image2",
                table: "Aqars",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Image1",
                table: "Aqars",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<int>(
                name: "AqarId",
                table: "ApplyOfferViewModel",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Area",
                table: "ApplyOfferViewModel",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "ApplyOfferViewModel",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EndDate",
                table: "ApplyOfferViewModel",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Image1",
                table: "ApplyOfferViewModel",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Image2",
                table: "ApplyOfferViewModel",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Image3",
                table: "ApplyOfferViewModel",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Image4",
                table: "ApplyOfferViewModel",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Image5",
                table: "ApplyOfferViewModel",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PostDate",
                table: "ApplyOfferViewModel",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Record",
                table: "ApplyOfferViewModel",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Region",
                table: "ApplyOfferViewModel",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "State",
                table: "ApplyOfferViewModel",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Target",
                table: "ApplyOfferViewModel",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "Time",
                table: "ApplyOfferViewModel",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "ApplyOfferViewModel",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "UserId",
                table: "ApplyOfferViewModel",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddForeignKey(
                name: "FK_AqarUsers_Aqars_AqarId",
                table: "AqarUsers",
                column: "AqarId",
                principalTable: "Aqars",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_AqarUsers_AspNetUsers_UserId",
                table: "AqarUsers",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }
    }
}
