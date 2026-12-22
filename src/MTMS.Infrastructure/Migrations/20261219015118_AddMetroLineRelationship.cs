
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MTMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMetroLineRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Create MetroLines table
            migrationBuilder.CreateTable(
                name: "MetroLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LineCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    LineName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MetroLines", x => x.Id);
                });

            // Create StationLines linking table
            migrationBuilder.CreateTable(
                name: "StationLines",
                columns: table => new
                {
                    StationId = table.Column<int>(type: "int", nullable: false),
                    MetroLineId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        "PK_StationLines",
                        x => new { x.StationId, x.MetroLineId });

                    table.ForeignKey(
                        name: "FK_StationLines_MetroLines_MetroLineId",
                        column: x => x.MetroLineId,
                        principalTable: "MetroLines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);

                    table.ForeignKey(
                        name: "FK_StationLines_Stations_StationId",
                        column: x => x.StationId,
                        principalTable: "Stations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Transfer existing distinct line names into MetroLines
            migrationBuilder.Sql(@"
                ;WITH DistinctLines AS
                (
                    SELECT DISTINCT
                        LTRIM(RTRIM(LineName)) AS LineName
                    FROM Stations
                    WHERE NULLIF(LTRIM(RTRIM(LineName)), '') IS NOT NULL
                ),
                NumberedLines AS
                (
                    SELECT
                        LineName,
                        ROW_NUMBER() OVER (ORDER BY LineName) AS RowNum
                    FROM DistinctLines
                )
                INSERT INTO MetroLines (LineCode, LineName, IsActive)
                SELECT
                    'L' + RIGHT('000000000' + CAST(RowNum AS VARCHAR(9)), 9),
                    LineName,
                    1
                FROM NumberedLines;

                -- Connect existing stations to their metro lines
                INSERT INTO StationLines (StationId, MetroLineId)
                SELECT
                    s.Id,
                    ml.Id
                FROM Stations s
                INNER JOIN MetroLines ml
                    ON ml.LineName = LTRIM(RTRIM(s.LineName));
            ");

            // Create indexes
            migrationBuilder.CreateIndex(
                name: "IX_MetroLines_LineCode",
                table: "MetroLines",
                column: "LineCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StationLines_MetroLineId",
                table: "StationLines",
                column: "MetroLineId");

            // Drop old column only after transferring the data
            migrationBuilder.DropColumn(
                name: "LineName",
                table: "Stations");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Restore the old column
            migrationBuilder.AddColumn<string>(
                name: "LineName",
                table: "Stations",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            // Restore station line names before dropping new tables
            migrationBuilder.Sql(@"
                UPDATE s
                SET s.LineName = ml.LineName
                FROM Stations s
                INNER JOIN StationLines sl
                    ON sl.StationId = s.Id
                INNER JOIN MetroLines ml
                    ON ml.Id = sl.MetroLineId;
            ");

            migrationBuilder.DropTable(
                name: "StationLines");

            migrationBuilder.DropTable(
                name: "MetroLines");
        }
    }
}
