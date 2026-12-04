using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KirtiSagerConnect.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ResidentCommunity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CommunityPosts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    PostType = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "character varying(3000)", maxLength: 3000, nullable: false),
                    ContactPreference = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ArchivedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyVersion = table.Column<Guid>(type: "uuid", nullable: false),
                    ClientRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommunityPosts", x => x.Id);
                    table.CheckConstraint("CK_CommunityPost_Lifecycle", "(\"Status\" = 1 AND \"ResolvedAt\" IS NULL AND \"ArchivedAt\" IS NULL) OR (\"Status\" = 2 AND \"PostType\" BETWEEN 2 AND 5 AND \"ResolvedAt\" IS NOT NULL AND \"ArchivedAt\" IS NULL) OR (\"Status\" = 3 AND \"ArchivedAt\" IS NOT NULL)");
                    table.CheckConstraint("CK_CommunityPost_Values", "\"PostType\" BETWEEN 1 AND 6 AND \"Status\" BETWEEN 1 AND 3 AND \"ContactPreference\" BETWEEN 0 AND 3 AND length(trim(\"Title\")) > 0 AND length(trim(\"Description\")) > 0");
                    table.ForeignKey(
                        name: "FK_CommunityPosts_Users_AuthorUserId",
                        column: x => x.AuthorUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CommunityComments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CommunityPostId = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParentCommentId = table.Column<Guid>(type: "uuid", nullable: true),
                    Content = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    ConcurrencyVersion = table.Column<Guid>(type: "uuid", nullable: false),
                    ClientRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommunityComments", x => x.Id);
                    table.UniqueConstraint("AK_CommunityComments_Id_CommunityPostId", x => new { x.Id, x.CommunityPostId });
                    table.CheckConstraint("CK_CommunityComment_Content", "length(trim(\"Content\")) > 0 AND (\"ParentCommentId\" IS NULL OR \"ParentCommentId\" <> \"Id\")");
                    table.ForeignKey(
                        name: "FK_CommunityComments_CommunityComments_ParentCommentId_Communi~",
                        columns: x => new { x.ParentCommentId, x.CommunityPostId },
                        principalTable: "CommunityComments",
                        principalColumns: new[] { "Id", "CommunityPostId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CommunityComments_CommunityPosts_CommunityPostId",
                        column: x => x.CommunityPostId,
                        principalTable: "CommunityPosts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CommunityComments_Users_AuthorUserId",
                        column: x => x.AuthorUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CommunityPostImages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CommunityPostId = table.Column<Guid>(type: "uuid", nullable: false),
                    StorageKey = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    FileSize = table.Column<long>(type: "bigint", nullable: false),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ClientRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommunityPostImages", x => x.Id);
                    table.CheckConstraint("CK_CommunityImage_Values", "\"DisplayOrder\" BETWEEN 0 AND 2 AND \"FileSize\" > 0 AND \"ContentType\" = 'image/jpeg'");
                    table.ForeignKey(
                        name: "FK_CommunityPostImages_CommunityPosts_CommunityPostId",
                        column: x => x.CommunityPostId,
                        principalTable: "CommunityPosts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CommunityPostReactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CommunityPostId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommunityPostReactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommunityPostReactions_CommunityPosts_CommunityPostId",
                        column: x => x.CommunityPostId,
                        principalTable: "CommunityPosts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CommunityPostReactions_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CommunityContentReports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReporterUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CommunityPostId = table.Column<Guid>(type: "uuid", nullable: true),
                    CommunityCommentId = table.Column<Guid>(type: "uuid", nullable: true),
                    Reason = table.Column<int>(type: "integer", nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ReviewedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ResolutionNote = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommunityContentReports", x => x.Id);
                    table.CheckConstraint("CK_CommunityReport_Target", "(\"CommunityPostId\" IS NULL) <> (\"CommunityCommentId\" IS NULL) AND \"Reason\" BETWEEN 1 AND 8");
                    table.ForeignKey(
                        name: "FK_CommunityContentReports_CommunityComments_CommunityCommentId",
                        column: x => x.CommunityCommentId,
                        principalTable: "CommunityComments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CommunityContentReports_CommunityPosts_CommunityPostId",
                        column: x => x.CommunityPostId,
                        principalTable: "CommunityPosts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CommunityContentReports_Users_ReporterUserId",
                        column: x => x.ReporterUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CommunityComments_AuthorUserId_ClientRequestId",
                table: "CommunityComments",
                columns: new[] { "AuthorUserId", "ClientRequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CommunityComments_CommunityPostId_ParentCommentId_CreatedAt~",
                table: "CommunityComments",
                columns: new[] { "CommunityPostId", "ParentCommentId", "CreatedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_CommunityComments_ParentCommentId_CommunityPostId",
                table: "CommunityComments",
                columns: new[] { "ParentCommentId", "CommunityPostId" });

            migrationBuilder.CreateIndex(
                name: "IX_CommunityContentReports_CommunityCommentId",
                table: "CommunityContentReports",
                column: "CommunityCommentId");

            migrationBuilder.CreateIndex(
                name: "IX_CommunityContentReports_CommunityPostId",
                table: "CommunityContentReports",
                column: "CommunityPostId");

            migrationBuilder.CreateIndex(
                name: "IX_CommunityContentReports_ReporterUserId_CommunityCommentId",
                table: "CommunityContentReports",
                columns: new[] { "ReporterUserId", "CommunityCommentId" },
                unique: true,
                filter: "\"CommunityCommentId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CommunityContentReports_ReporterUserId_CommunityPostId",
                table: "CommunityContentReports",
                columns: new[] { "ReporterUserId", "CommunityPostId" },
                unique: true,
                filter: "\"CommunityPostId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CommunityContentReports_ReviewedAt_CreatedAt",
                table: "CommunityContentReports",
                columns: new[] { "ReviewedAt", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CommunityPostImages_CommunityPostId_ClientRequestId",
                table: "CommunityPostImages",
                columns: new[] { "CommunityPostId", "ClientRequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CommunityPostImages_CommunityPostId_DisplayOrder",
                table: "CommunityPostImages",
                columns: new[] { "CommunityPostId", "DisplayOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CommunityPostImages_StorageKey",
                table: "CommunityPostImages",
                column: "StorageKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CommunityPostReactions_CommunityPostId_UserId",
                table: "CommunityPostReactions",
                columns: new[] { "CommunityPostId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CommunityPostReactions_UserId",
                table: "CommunityPostReactions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_CommunityPosts_AuthorUserId_ClientRequestId",
                table: "CommunityPosts",
                columns: new[] { "AuthorUserId", "ClientRequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CommunityPosts_AuthorUserId_Status_CreatedAt_Id",
                table: "CommunityPosts",
                columns: new[] { "AuthorUserId", "Status", "CreatedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_CommunityPosts_PostType_Status_CreatedAt_Id",
                table: "CommunityPosts",
                columns: new[] { "PostType", "Status", "CreatedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_CommunityPosts_Status_CreatedAt_Id",
                table: "CommunityPosts",
                columns: new[] { "Status", "CreatedAt", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CommunityContentReports");

            migrationBuilder.DropTable(
                name: "CommunityPostImages");

            migrationBuilder.DropTable(
                name: "CommunityPostReactions");

            migrationBuilder.DropTable(
                name: "CommunityComments");

            migrationBuilder.DropTable(
                name: "CommunityPosts");
        }
    }
}
