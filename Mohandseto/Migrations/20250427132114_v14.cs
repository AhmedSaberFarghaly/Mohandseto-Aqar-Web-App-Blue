using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mohandseto.Migrations
{
    /// <inheritdoc />
    public partial class v14 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FeedBacks_AspNetUsers_user",
                table: "FeedBacks");

            migrationBuilder.DropIndex(
                name: "IX_FeedBacks_user",
                table: "FeedBacks");

            migrationBuilder.DropColumn(
                name: "user",
                table: "FeedBacks");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "user",
                table: "FeedBacks",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeedBacks_user",
                table: "FeedBacks",
                column: "user",
                unique: true,
                filter: "[user] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_FeedBacks_AspNetUsers_user",
                table: "FeedBacks",
                column: "user",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }
    }
}
