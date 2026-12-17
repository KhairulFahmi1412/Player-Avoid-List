using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace PlayerAvoidList.Migrations
{
    /// <inheritdoc />
    public partial class AddPalUsersAndPlayerCreator : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CreatedByUserId",
                table: "Players",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PalUsers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SsoSubject = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Issuer = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    DisplayName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PalUsers", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Players_CreatedByUserId",
                table: "Players",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PalUsers_Issuer_SsoSubject",
                table: "PalUsers",
                columns: new[] { "Issuer", "SsoSubject" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Players_PalUsers_CreatedByUserId",
                table: "Players",
                column: "CreatedByUserId",
                principalTable: "PalUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Players_PalUsers_CreatedByUserId",
                table: "Players");

            migrationBuilder.DropTable(
                name: "PalUsers");

            migrationBuilder.DropIndex(
                name: "IX_Players_CreatedByUserId",
                table: "Players");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                table: "Players");
        }
    }
}
