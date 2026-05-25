using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Mohandseto.Migrations
{
    /// <inheritdoc />
    public partial class v4 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Aqars_State_State",
                table: "Aqars");

            migrationBuilder.DropTable(
                name: "State");

            migrationBuilder.CreateTable(
                name: "states",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_states", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "states",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "متاح" },
                    { 2, "غير متاح" }
                });

            migrationBuilder.AddForeignKey(
                name: "FK_Aqars_states_State",
                table: "Aqars",
                column: "State",
                principalTable: "states",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Aqars_states_State",
                table: "Aqars");

            migrationBuilder.DropTable(
                name: "states");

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

            migrationBuilder.InsertData(
                table: "State",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "متاح" },
                    { 2, "غير متاح" }
                });

            migrationBuilder.AddForeignKey(
                name: "FK_Aqars_State_State",
                table: "Aqars",
                column: "State",
                principalTable: "State",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction
                );
        }
    }
}
