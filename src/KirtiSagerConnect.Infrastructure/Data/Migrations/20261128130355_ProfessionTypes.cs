using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KirtiSagerConnect.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ProfessionTypes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Address",
                table: "Businesses",
                type: "character varying(240)",
                maxLength: 240,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CompanyName",
                table: "Businesses",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "JobProfession",
                table: "Businesses",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "JobTitle",
                table: "Businesses",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ListingType",
                table: "Businesses",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "Business");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Address",
                table: "Businesses");

            migrationBuilder.DropColumn(
                name: "CompanyName",
                table: "Businesses");

            migrationBuilder.DropColumn(
                name: "JobProfession",
                table: "Businesses");

            migrationBuilder.DropColumn(
                name: "JobTitle",
                table: "Businesses");

            migrationBuilder.DropColumn(
                name: "ListingType",
                table: "Businesses");
        }
    }
}
