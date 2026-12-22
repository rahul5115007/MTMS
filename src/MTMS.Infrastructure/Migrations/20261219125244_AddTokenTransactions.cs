using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MTMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTokenTransactions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TokenTransactions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TokenNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    OriginStationId = table.Column<int>(type: "int", nullable: false),
                    OriginStationName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DestinationStationId = table.Column<int>(type: "int", nullable: false),
                    DestinationStationName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DistanceKm = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    FareAmount = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    FareProduct = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FarePolicyId = table.Column<int>(type: "int", nullable: false),
                    PolicyName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FareSlabId = table.Column<int>(type: "int", nullable: false),
                    JourneyDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IssuedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PaymentMethod = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    UsedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TokenTransactions", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TokenTransactions_TokenNumber",
                table: "TokenTransactions",
                column: "TokenNumber",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TokenTransactions");
        }
    }
}
