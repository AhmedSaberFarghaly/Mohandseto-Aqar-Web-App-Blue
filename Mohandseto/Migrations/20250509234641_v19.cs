using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mohandseto.Migrations
{
    /// <inheritdoc />
    public partial class v19 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_states_Marketing_MarketingId",
                table: "states");

            migrationBuilder.DropIndex(
                name: "IX_states_MarketingId",
                table: "states");

            migrationBuilder.DropColumn(
                name: "MarketingId",
                table: "states");

            migrationBuilder.AddColumn<string>(
                name: "states",
                table: "Marketing",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "states",
                table: "Marketing");

            migrationBuilder.AddColumn<int>(
                name: "MarketingId",
                table: "states",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_states_MarketingId",
                table: "states",
                column: "MarketingId");

            migrationBuilder.AddForeignKey(
                name: "FK_states_Marketing_MarketingId",
                table: "states",
                column: "MarketingId",
                principalTable: "Marketing",
                principalColumn: "Id");
        }
    }
}
