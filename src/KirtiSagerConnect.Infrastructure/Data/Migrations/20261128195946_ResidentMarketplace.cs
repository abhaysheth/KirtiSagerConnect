using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace KirtiSagerConnect.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ResidentMarketplace : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MarketplaceCategories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarketplaceCategories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MarketplaceListings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerResidentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ListingType = table.Column<int>(type: "integer", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "character varying(3000)", maxLength: 3000, nullable: false),
                    Price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    IsNegotiable = table.Column<bool>(type: "boolean", nullable: false),
                    ItemCondition = table.Column<int>(type: "integer", nullable: true),
                    ExpectedExchangeItem = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ContactNumber = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    WhatsAppNumber = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    ContactPreference = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    PublishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarketplaceListings", x => x.Id);
                    table.CheckConstraint("CK_Marketplace_Enums", "\"ListingType\" BETWEEN 1 AND 4 AND \"Status\" BETWEEN 1 AND 5 AND \"ContactPreference\" BETWEEN 1 AND 3 AND (\"ItemCondition\" IS NULL OR \"ItemCondition\" BETWEEN 1 AND 4)");
                    table.CheckConstraint("CK_Marketplace_Price", "\"Price\" IS NULL OR \"Price\" >= 0");
                    table.CheckConstraint("CK_Marketplace_Type", "(\"ListingType\" <> 1 OR (\"Price\" > 0 AND \"Price\" IS NOT NULL AND \"ItemCondition\" IS NOT NULL)) AND (\"ListingType\" <> 2 OR (\"Price\" = 0 AND \"Price\" IS NOT NULL AND NOT \"IsNegotiable\" AND \"ItemCondition\" IS NOT NULL)) AND (\"ListingType\" <> 4 OR (\"ItemCondition\" IS NOT NULL AND length(trim(\"ExpectedExchangeItem\")) > 0 AND \"ExpectedExchangeItem\" IS NOT NULL))");
                    table.ForeignKey(
                        name: "FK_MarketplaceListings_MarketplaceCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "MarketplaceCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MarketplaceListings_Users_OwnerResidentId",
                        column: x => x.OwnerResidentId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MarketplaceListingImages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MarketplaceListingId = table.Column<Guid>(type: "uuid", nullable: false),
                    StorageKey = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    FileSize = table.Column<long>(type: "bigint", nullable: false),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarketplaceListingImages", x => x.Id);
                    table.CheckConstraint("CK_Marketplace_ImageOrder", "\"DisplayOrder\" BETWEEN 0 AND 4 AND \"FileSize\" > 0");
                    table.ForeignKey(
                        name: "FK_MarketplaceListingImages_MarketplaceListings_MarketplaceLis~",
                        column: x => x.MarketplaceListingId,
                        principalTable: "MarketplaceListings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "MarketplaceCategories",
                columns: new[] { "Id", "DisplayOrder", "IsActive", "Name" },
                values: new object[,]
                {
                    { new Guid("30000000-0000-0000-0000-000000000001"), 0, true, "Furniture" },
                    { new Guid("30000000-0000-0000-0000-000000000002"), 1, true, "Electronics" },
                    { new Guid("30000000-0000-0000-0000-000000000003"), 2, true, "Home Appliances" },
                    { new Guid("30000000-0000-0000-0000-000000000004"), 3, true, "Baby & Kids" },
                    { new Guid("30000000-0000-0000-0000-000000000005"), 4, true, "Books & Education" },
                    { new Guid("30000000-0000-0000-0000-000000000006"), 5, true, "Vehicles & Accessories" },
                    { new Guid("30000000-0000-0000-0000-000000000007"), 6, true, "Sports & Fitness" },
                    { new Guid("30000000-0000-0000-0000-000000000008"), 7, true, "Fashion & Accessories" },
                    { new Guid("30000000-0000-0000-0000-000000000009"), 8, true, "Home & Kitchen" },
                    { new Guid("30000000-0000-0000-0000-000000000010"), 9, true, "Other" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_MarketplaceCategories_Name",
                table: "MarketplaceCategories",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MarketplaceListingImages_MarketplaceListingId_DisplayOrder",
                table: "MarketplaceListingImages",
                columns: new[] { "MarketplaceListingId", "DisplayOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MarketplaceListingImages_StorageKey",
                table: "MarketplaceListingImages",
                column: "StorageKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MarketplaceListings_CategoryId_ListingType_Price",
                table: "MarketplaceListings",
                columns: new[] { "CategoryId", "ListingType", "Price" });

            migrationBuilder.CreateIndex(
                name: "IX_MarketplaceListings_OwnerResidentId_Status",
                table: "MarketplaceListings",
                columns: new[] { "OwnerResidentId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_MarketplaceListings_Status_ExpiresAt_PublishedAt",
                table: "MarketplaceListings",
                columns: new[] { "Status", "ExpiresAt", "PublishedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MarketplaceListingImages");

            migrationBuilder.DropTable(
                name: "MarketplaceListings");

            migrationBuilder.DropTable(
                name: "MarketplaceCategories");
        }
    }
}
