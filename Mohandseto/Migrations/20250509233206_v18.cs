using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mohandseto.Migrations
{
    /// <inheritdoc />
    public partial class v18 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MarketingId",
                table: "states",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Marketing",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AqarNo = table.Column<int>(type: "int", nullable: false),
                    Region = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    phone = table.Column<int>(type: "int", nullable: false),
                    Area = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<int>(type: "int", nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Marketing", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Marketing_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_states_MarketingId",
                table: "states",
                column: "MarketingId");

            migrationBuilder.CreateIndex(
                name: "IX_Marketing_UserId",
                table: "Marketing",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_states_Marketing_MarketingId",
                table: "states",
                column: "MarketingId",
                principalTable: "Marketing",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_states_Marketing_MarketingId",
                table: "states");

            migrationBuilder.DropTable(
                name: "Marketing");

            migrationBuilder.DropIndex(
                name: "IX_states_MarketingId",
                table: "states");

            migrationBuilder.DropColumn(
                name: "MarketingId",
                table: "states");
        }
    }
}
