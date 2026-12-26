using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlayerAvoidList.Migrations
{
    /// <inheritdoc />
    public partial class AddSteamTrackingFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LatestSteamName",
                table: "Players",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SteamId64",
                table: "Players",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SteamNameLastUpdated",
                table: "Players",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LatestSteamName",
                table: "Players");

            migrationBuilder.DropColumn(
                name: "SteamId64",
                table: "Players");

            migrationBuilder.DropColumn(
                name: "SteamNameLastUpdated",
                table: "Players");
        }
    }
}
