using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MTMS.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTotpReplayProtection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "LastUsedTotpStep",
                table: "AspNetUsers",
                type: "bigint",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastUsedTotpStep",
                table: "AspNetUsers");
        }
    }
}
