using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mohandseto.Migrations
{
    /// <inheritdoc />
    public partial class PerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AqarUsers_AqarId",
                table: "AqarUsers");

            migrationBuilder.DropIndex(
                name: "IX_AqarUsers_UserId",
                table: "AqarUsers");

            migrationBuilder.CreateIndex(
                name: "IX_Marketing_softDelete_Id",
                table: "Marketing",
                columns: new[] { "softDelete", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_AqarUsers_AqarId_PriceOffer",
                table: "AqarUsers",
                columns: new[] { "AqarId", "PriceOffer" });

            migrationBuilder.CreateIndex(
                name: "IX_AqarUsers_UserId_Time",
                table: "AqarUsers",
                columns: new[] { "UserId", "Time" });

            migrationBuilder.CreateIndex(
                name: "IX_Aqars_SoftDelete_Area",
                table: "Aqars",
                columns: new[] { "SoftDelete", "Area" });

            migrationBuilder.CreateIndex(
                name: "IX_Aqars_SoftDelete_OfferType_Type",
                table: "Aqars",
                columns: new[] { "SoftDelete", "OfferType", "Type" });

            migrationBuilder.CreateIndex(
                name: "IX_Aqars_SoftDelete_PostDate_Id",
                table: "Aqars",
                columns: new[] { "SoftDelete", "PostDate", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Marketing_softDelete_Id",
                table: "Marketing");

            migrationBuilder.DropIndex(
                name: "IX_AqarUsers_AqarId_PriceOffer",
                table: "AqarUsers");

            migrationBuilder.DropIndex(
                name: "IX_AqarUsers_UserId_Time",
                table: "AqarUsers");

            migrationBuilder.DropIndex(
                name: "IX_Aqars_SoftDelete_Area",
                table: "Aqars");

            migrationBuilder.DropIndex(
                name: "IX_Aqars_SoftDelete_OfferType_Type",
                table: "Aqars");

            migrationBuilder.DropIndex(
                name: "IX_Aqars_SoftDelete_PostDate_Id",
                table: "Aqars");

            migrationBuilder.CreateIndex(
                name: "IX_AqarUsers_AqarId",
                table: "AqarUsers",
                column: "AqarId");

            migrationBuilder.CreateIndex(
                name: "IX_AqarUsers_UserId",
                table: "AqarUsers",
                column: "UserId");
        }
    }
}
