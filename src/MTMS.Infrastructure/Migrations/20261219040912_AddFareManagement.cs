using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MTMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddFareManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FarePolicies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PolicyName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FareProduct = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    EffectiveFrom = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EffectiveTo = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FarePolicies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FareSlabs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FarePolicyId = table.Column<int>(type: "int", nullable: false),
                    MinimumDistanceKm = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    MaximumDistanceKm = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    WeekdayFare = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    SundayHolidayFare = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FareSlabs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FareSlabs_FarePolicies_FarePolicyId",
                        column: x => x.FarePolicyId,
                        principalTable: "FarePolicies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FareSlabs_FarePolicyId",
                table: "FareSlabs",
                column: "FarePolicyId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FareSlabs");

            migrationBuilder.DropTable(
                name: "FarePolicies");
        }
    }
}
