using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mohandseto.Migrations
{
    /// <inheritdoc />
    public partial class AqarRegionTargetIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Target",
                table: "Aqars",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Region",
                table: "Aqars",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateIndex(
                name: "IX_Aqars_SoftDelete_Region",
                table: "Aqars",
                columns: new[] { "SoftDelete", "Region" });

            migrationBuilder.CreateIndex(
                name: "IX_Aqars_SoftDelete_Target",
                table: "Aqars",
                columns: new[] { "SoftDelete", "Target" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Aqars_SoftDelete_Region",
                table: "Aqars");

            migrationBuilder.DropIndex(
                name: "IX_Aqars_SoftDelete_Target",
                table: "Aqars");

            migrationBuilder.AlterColumn<string>(
                name: "Target",
                table: "Aqars",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "Region",
                table: "Aqars",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");
        }
    }
}
