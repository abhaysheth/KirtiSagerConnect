using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KirtiSagerConnect.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class SocietyNotices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SocietyNotices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PublisherUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    LastEditorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Category = table.Column<int>(type: "integer", nullable: false),
                    Priority = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "character varying(3000)", maxLength: 3000, nullable: false),
                    IsPinned = table.Column<bool>(type: "boolean", nullable: false),
                    PublishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ArchivedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyVersion = table.Column<Guid>(type: "uuid", nullable: false),
                    ClientRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SocietyNotices", x => x.Id);
                    table.CheckConstraint("CK_Notice_Enums", "\"Category\" BETWEEN 1 AND 8 AND \"Priority\" BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_Notice_Expiry", "\"ExpiresAt\" IS NULL OR \"ExpiresAt\" > \"PublishedAt\"");
                    table.CheckConstraint("CK_Notice_Text", "length(btrim(\"Title\")) > 0 AND length(btrim(\"Description\")) > 0");
                    table.ForeignKey(
                        name: "FK_SocietyNotices_Users_LastEditorUserId",
                        column: x => x.LastEditorUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SocietyNotices_Users_PublisherUserId",
                        column: x => x.PublisherUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NoticeChangeAudits",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    NoticeId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Action = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    OldVersion = table.Column<Guid>(type: "uuid", nullable: true),
                    NewVersion = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NoticeChangeAudits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NoticeChangeAudits_SocietyNotices_NoticeId",
                        column: x => x.NoticeId,
                        principalTable: "SocietyNotices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NoticeChangeAudits_Users_ActorUserId",
                        column: x => x.ActorUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SocietyNoticeReads",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    NoticeId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReadAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SocietyNoticeReads", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SocietyNoticeReads_SocietyNotices_NoticeId",
                        column: x => x.NoticeId,
                        principalTable: "SocietyNotices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SocietyNoticeReads_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NoticeChangeAudits_ActorUserId",
                table: "NoticeChangeAudits",
                column: "ActorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_NoticeChangeAudits_NoticeId_OccurredAt",
                table: "NoticeChangeAudits",
                columns: new[] { "NoticeId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SocietyNoticeReads_NoticeId_UserId",
                table: "SocietyNoticeReads",
                columns: new[] { "NoticeId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SocietyNoticeReads_UserId",
                table: "SocietyNoticeReads",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_SocietyNotices_ArchivedAt_ExpiresAt_Priority_PublishedAt",
                table: "SocietyNotices",
                columns: new[] { "ArchivedAt", "ExpiresAt", "Priority", "PublishedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SocietyNotices_LastEditorUserId",
                table: "SocietyNotices",
                column: "LastEditorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SocietyNotices_PublisherUserId_ClientRequestId",
                table: "SocietyNotices",
                columns: new[] { "PublisherUserId", "ClientRequestId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NoticeChangeAudits");

            migrationBuilder.DropTable(
                name: "SocietyNoticeReads");

            migrationBuilder.DropTable(
                name: "SocietyNotices");
        }
    }
}
