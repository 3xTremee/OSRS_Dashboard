using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Osrs.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class RaidKcAndAwakenedUndo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PendingAwakenedKc",
                table: "Progress",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Raids_Kc",
                table: "Raids",
                column: "Kc",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Raids_Kc",
                table: "Raids");

            migrationBuilder.DropColumn(
                name: "PendingAwakenedKc",
                table: "Progress");
        }
    }
}
