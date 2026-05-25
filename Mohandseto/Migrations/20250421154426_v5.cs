using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Mohandseto.Migrations
{
    /// <inheritdoc />
    public partial class v5 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "OfferType",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "OfferType",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "OfferType",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "TypesOfAqar",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "TypesOfAqar",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "TypesOfAqar",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "TypesOfAqar",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "TypesOfAqar",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "TypesOfAqar",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "TypesOfAqar",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "TypesOfAqar",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "states",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "states",
                keyColumn: "Id",
                keyValue: 2);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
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

            migrationBuilder.InsertData(
                table: "states",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "متاح" },
                    { 2, "غير متاح" }
                });
        }
    }
}
