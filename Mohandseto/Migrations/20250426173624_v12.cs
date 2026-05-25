using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mohandseto.Migrations
{
    /// <inheritdoc />
    public partial class v12 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Aqars_OurParteners_PartnerId",
                table: "Aqars");

            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_FeedBack_FeedbackId",
                table: "AspNetUsers");

            migrationBuilder.DropForeignKey(
                name: "FK_FeedBack_AspNetUsers_user",
                table: "FeedBack");

            migrationBuilder.DropPrimaryKey(
                name: "PK_OurParteners",
                table: "OurParteners");

            migrationBuilder.DropPrimaryKey(
                name: "PK_FeedBack",
                table: "FeedBack");

            migrationBuilder.RenameTable(
                name: "OurParteners",
                newName: "Parteners");

            migrationBuilder.RenameTable(
                name: "FeedBack",
                newName: "FeedBacks");

            migrationBuilder.RenameIndex(
                name: "IX_FeedBack_user",
                table: "FeedBacks",
                newName: "IX_FeedBacks_user");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Parteners",
                table: "Parteners",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_FeedBacks",
                table: "FeedBacks",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Aqars_Parteners_PartnerId",
                table: "Aqars",
                column: "PartnerId",
                principalTable: "Parteners",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_FeedBacks_FeedbackId",
                table: "AspNetUsers",
                column: "FeedbackId",
                principalTable: "FeedBacks",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_FeedBacks_AspNetUsers_user",
                table: "FeedBacks",
                column: "user",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Aqars_Parteners_PartnerId",
                table: "Aqars");

            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_FeedBacks_FeedbackId",
                table: "AspNetUsers");

            migrationBuilder.DropForeignKey(
                name: "FK_FeedBacks_AspNetUsers_user",
                table: "FeedBacks");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Parteners",
                table: "Parteners");

            migrationBuilder.DropPrimaryKey(
                name: "PK_FeedBacks",
                table: "FeedBacks");

            migrationBuilder.RenameTable(
                name: "Parteners",
                newName: "OurParteners");

            migrationBuilder.RenameTable(
                name: "FeedBacks",
                newName: "FeedBack");

            migrationBuilder.RenameIndex(
                name: "IX_FeedBacks_user",
                table: "FeedBack",
                newName: "IX_FeedBack_user");

            migrationBuilder.AddPrimaryKey(
                name: "PK_OurParteners",
                table: "OurParteners",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_FeedBack",
                table: "FeedBack",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Aqars_OurParteners_PartnerId",
                table: "Aqars",
                column: "PartnerId",
                principalTable: "OurParteners",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_FeedBack_FeedbackId",
                table: "AspNetUsers",
                column: "FeedbackId",
                principalTable: "FeedBack",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_FeedBack_AspNetUsers_user",
                table: "FeedBack",
                column: "user",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }
    }
}
