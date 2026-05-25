using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mohandseto.Migrations
{
    /// <inheritdoc />
    public partial class v11 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Aqars_OurParteners_PartnerId",
                table: "Aqars");

            migrationBuilder.AddColumn<int>(
                name: "FeedbackId",
                table: "AspNetUsers",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "PartnerId",
                table: "Aqars",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "FeedBack",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Subject = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Email = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    user = table.Column<string>(type: "nvarchar(450)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeedBack", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FeedBack_AspNetUsers_user",
                        column: x => x.user,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_FeedbackId",
                table: "AspNetUsers",
                column: "FeedbackId");

            migrationBuilder.CreateIndex(
                name: "IX_FeedBack_user",
                table: "FeedBack",
                column: "user",
                unique: true,
                filter: "[user] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Aqars_OurParteners_PartnerId",
                table: "Aqars",
                column: "PartnerId",
                principalTable: "OurParteners",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_FeedBack_FeedbackId",
                table: "AspNetUsers",
                column: "FeedbackId",
                principalTable: "FeedBack",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Aqars_OurParteners_PartnerId",
                table: "Aqars");

            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_FeedBack_FeedbackId",
                table: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "FeedBack");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_FeedbackId",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "FeedbackId",
                table: "AspNetUsers");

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
    }
}
