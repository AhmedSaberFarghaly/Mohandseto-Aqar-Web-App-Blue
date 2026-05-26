using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mohandseto.Migrations
{
    /// <inheritdoc />
    public partial class AqarTargetRegionLookups : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AqarRegions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    SoftDelete = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AqarRegions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AqarTargets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    SoftDelete = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AqarTargets", x => x.Id);
                });

            migrationBuilder.Sql(@"
INSERT INTO AqarTargets (Name, DisplayOrder, SoftDelete)
SELECT DISTINCT LTRIM(RTRIM(Target)), 0, 0
FROM Aqars
WHERE Target IS NOT NULL
  AND LTRIM(RTRIM(Target)) <> ''
  AND NOT EXISTS (
      SELECT 1 FROM AqarTargets t WHERE t.Name = LTRIM(RTRIM(Aqars.Target))
  );

INSERT INTO AqarRegions (Name, DisplayOrder, SoftDelete)
SELECT DISTINCT LTRIM(RTRIM(Region)), 0, 0
FROM Aqars
WHERE Region IS NOT NULL
  AND LTRIM(RTRIM(Region)) <> ''
  AND NOT EXISTS (
      SELECT 1 FROM AqarRegions r WHERE r.Name = LTRIM(RTRIM(Aqars.Region))
  );

INSERT INTO AqarRegions (Name, DisplayOrder, SoftDelete)
SELECT DISTINCT LTRIM(RTRIM(Region)), 0, 0
FROM Marketing
WHERE Region IS NOT NULL
  AND LTRIM(RTRIM(Region)) <> ''
  AND NOT EXISTS (
      SELECT 1 FROM AqarRegions r WHERE r.Name = LTRIM(RTRIM(Marketing.Region))
  );

INSERT INTO AqarRegions (Name, DisplayOrder, SoftDelete)
SELECT DISTINCT LTRIM(RTRIM(Region)), 0, 0
FROM PurchaseRequests
WHERE Region IS NOT NULL
  AND LTRIM(RTRIM(Region)) <> ''
  AND NOT EXISTS (
      SELECT 1 FROM AqarRegions r WHERE r.Name = LTRIM(RTRIM(PurchaseRequests.Region))
  );
");

            migrationBuilder.CreateIndex(
                name: "IX_AqarRegions_SoftDelete_DisplayOrder",
                table: "AqarRegions",
                columns: new[] { "SoftDelete", "DisplayOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_AqarTargets_SoftDelete_DisplayOrder",
                table: "AqarTargets",
                columns: new[] { "SoftDelete", "DisplayOrder" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AqarRegions");

            migrationBuilder.DropTable(
                name: "AqarTargets");
        }
    }
}
