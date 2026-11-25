using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Investment_Tracker.Migrations
{
    /// <inheritdoc />
    public partial class AddAssetForecast : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "accuracyCheckedOn",
                table: "Assets",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "forecastGeneratedOn",
                table: "Assets",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "forecastVolatility",
                table: "Assets",
                type: "TEXT",
                precision: 18,
                scale: 8,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "modelMape",
                table: "Assets",
                type: "TEXT",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "naiveMape",
                table: "Assets",
                type: "TEXT",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AssetForecasts",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    assetId = table.Column<int>(type: "INTEGER", nullable: false),
                    step = table.Column<int>(type: "INTEGER", nullable: false),
                    date = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    estimate = table.Column<decimal>(type: "TEXT", precision: 18, scale: 8, nullable: false),
                    lower = table.Column<decimal>(type: "TEXT", precision: 18, scale: 8, nullable: false),
                    upper = table.Column<decimal>(type: "TEXT", precision: 18, scale: 8, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssetForecasts", x => x.id);
                    table.ForeignKey(
                        name: "FK_AssetForecasts_Assets_assetId",
                        column: x => x.assetId,
                        principalTable: "Assets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssetForecasts_assetId_step",
                table: "AssetForecasts",
                columns: new[] { "assetId", "step" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AssetForecasts");

            migrationBuilder.DropColumn(
                name: "accuracyCheckedOn",
                table: "Assets");

            migrationBuilder.DropColumn(
                name: "forecastGeneratedOn",
                table: "Assets");

            migrationBuilder.DropColumn(
                name: "forecastVolatility",
                table: "Assets");

            migrationBuilder.DropColumn(
                name: "modelMape",
                table: "Assets");

            migrationBuilder.DropColumn(
                name: "naiveMape",
                table: "Assets");
        }
    }
}
