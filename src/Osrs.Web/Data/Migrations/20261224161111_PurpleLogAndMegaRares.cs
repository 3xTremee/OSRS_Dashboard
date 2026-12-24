using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Osrs.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class PurpleLogAndMegaRares : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EarlierTeamPurples",
                table: "Progress",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "MegaRares",
                columns: table => new
                {
                    ItemKey = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Owned = table.Column<int>(type: "integer", nullable: false),
                    Received = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MegaRares", x => x.ItemKey);
                });

            migrationBuilder.CreateTable(
                name: "TeamPurples",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ItemKey = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    Kc = table.Column<int>(type: "integer", nullable: true),
                    TeamSize = table.Column<int>(type: "integer", nullable: true),
                    SeenOn = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeamPurples", x => x.Id);
                });

            migrationBuilder.AddColumn<int>(
                name: "TeamSize",
                table: "Drops",
                type: "integer",
                nullable: true);

            // The raid log is replaced by the purple log, so its purples move there before the table goes.
            migrationBuilder.Sql("""
                UPDATE "Drops" SET "TeamSize" = r."TeamSize" FROM "Raids" r WHERE r."Id" = "Drops"."RaidId";
                INSERT INTO "TeamPurples" ("Kc", "TeamSize", "SeenOn")
                SELECT "Kc", "TeamSize", "CompletedOn" FROM "Raids" WHERE "Outcome" = 'Teammate' ORDER BY "Kc";
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_Drops_Raids_RaidId",
                table: "Drops");

            migrationBuilder.DropIndex(
                name: "IX_Drops_RaidId",
                table: "Drops");

            migrationBuilder.DropColumn(
                name: "RaidId",
                table: "Drops");

            migrationBuilder.DropTable(
                name: "Raids");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MegaRares");

            migrationBuilder.DropTable(
                name: "TeamPurples");

            migrationBuilder.DropColumn(
                name: "EarlierTeamPurples",
                table: "Progress");

            migrationBuilder.DropColumn(
                name: "TeamSize",
                table: "Drops");

            migrationBuilder.AddColumn<int>(
                name: "RaidId",
                table: "Drops",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Raids",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CompletedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    ContributionPercent = table.Column<double>(type: "double precision", nullable: true),
                    Kc = table.Column<int>(type: "integer", nullable: false),
                    Outcome = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    OwnDeaths = table.Column<int>(type: "integer", nullable: false),
                    TeamSize = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Raids", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Drops_RaidId",
                table: "Drops",
                column: "RaidId");

            migrationBuilder.CreateIndex(
                name: "IX_Raids_Kc",
                table: "Raids",
                column: "Kc",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Drops_Raids_RaidId",
                table: "Drops",
                column: "RaidId",
                principalTable: "Raids",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
