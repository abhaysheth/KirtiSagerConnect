using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KirtiSagerConnect.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class SocietyEventsCarpoolAndImages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CarpoolListings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ListingType = table.Column<int>(type: "integer", nullable: false),
                    ScheduleType = table.Column<int>(type: "integer", nullable: false),
                    PickupLocation = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Destination = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    DepartureDate = table.Column<DateOnly>(type: "date", nullable: true),
                    DepartureTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    RecurringWeekdays = table.Column<int>(type: "integer", nullable: false),
                    TimeZoneId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ReturnTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    Seats = table.Column<int>(type: "integer", nullable: false),
                    CostSharingPreference = table.Column<int>(type: "integer", nullable: false),
                    Description = table.Column<string>(type: "character varying(3000)", maxLength: 3000, nullable: false),
                    ContactPreference = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ConcurrencyVersion = table.Column<Guid>(type: "uuid", nullable: false),
                    ClientRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CarpoolListings", x => x.Id);
                    table.CheckConstraint("CK_Ride_Enums", "\"ListingType\" BETWEEN 1 AND 2 AND \"ScheduleType\" BETWEEN 1 AND 2 AND \"Status\" BETWEEN 1 AND 4 AND \"ContactPreference\" BETWEEN 1 AND 3 AND \"CostSharingPreference\" BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_Ride_Return", "\"ReturnTime\" IS NULL OR \"ReturnTime\" > \"DepartureTime\"");
                    table.CheckConstraint("CK_Ride_Schedule", "(\"ScheduleType\" = 1 AND \"DepartureDate\" IS NOT NULL AND \"RecurringWeekdays\" = 0) OR (\"ScheduleType\" = 2 AND \"DepartureDate\" IS NULL AND \"RecurringWeekdays\" BETWEEN 1 AND 127)");
                    table.CheckConstraint("CK_Ride_Seats", "\"Seats\" BETWEEN 1 AND 8");
                    table.CheckConstraint("CK_Ride_Text", "length(btrim(\"PickupLocation\")) > 0 AND length(btrim(\"Destination\")) > 0");
                    table.CheckConstraint("CK_Ride_Zone", "\"TimeZoneId\" = 'Asia/Kolkata'");
                    table.ForeignKey(
                        name: "FK_CarpoolListings_Users_OwnerUserId",
                        column: x => x.OwnerUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SocietyEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizerUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsOfficial = table.Column<bool>(type: "boolean", nullable: false),
                    Category = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "character varying(3000)", maxLength: 3000, nullable: false),
                    Venue = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    StartsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EndsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    RsvpDeadline = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    MaximumParticipants = table.Column<int>(type: "integer", nullable: true),
                    ScheduleLocked = table.Column<bool>(type: "boolean", nullable: false),
                    ContactPreference = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CancelledAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ArchivedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyVersion = table.Column<Guid>(type: "uuid", nullable: false),
                    ClientRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SocietyEvents", x => x.Id);
                    table.CheckConstraint("CK_Event_Capacity", "\"MaximumParticipants\" IS NULL OR \"MaximumParticipants\" BETWEEN 1 AND 10000");
                    table.CheckConstraint("CK_Event_Dates", "(\"EndsAt\" IS NULL OR \"EndsAt\" > \"StartsAt\") AND (\"RsvpDeadline\" IS NULL OR \"RsvpDeadline\" <= \"StartsAt\")");
                    table.CheckConstraint("CK_Event_Enums", "\"Category\" BETWEEN 1 AND 8 AND \"Status\" BETWEEN 1 AND 3 AND \"ContactPreference\" BETWEEN 0 AND 3");
                    table.CheckConstraint("CK_Event_Text", "length(btrim(\"Title\")) > 0 AND length(btrim(\"Description\")) > 0 AND length(btrim(\"Venue\")) > 0");
                    table.ForeignKey(
                        name: "FK_SocietyEvents_Users_OrganizerUserId",
                        column: x => x.OrganizerUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ActivityImages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    NoticeId = table.Column<Guid>(type: "uuid", nullable: true),
                    EventId = table.Column<Guid>(type: "uuid", nullable: true),
                    StorageKey = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    FileSize = table.Column<long>(type: "bigint", nullable: false),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                    ClientRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivityImages", x => x.Id);
                    table.CheckConstraint("CK_ActivityImage_Size", "\"FileSize\" > 0");
                    table.CheckConstraint("CK_ActivityImage_Target", "(\"NoticeId\" IS NOT NULL AND \"EventId\" IS NULL AND \"DisplayOrder\" BETWEEN 0 AND 2) OR (\"NoticeId\" IS NULL AND \"EventId\" IS NOT NULL AND \"DisplayOrder\" = 0)");
                    table.ForeignKey(
                        name: "FK_ActivityImages_SocietyEvents_EventId",
                        column: x => x.EventId,
                        principalTable: "SocietyEvents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ActivityImages_SocietyNotices_NoticeId",
                        column: x => x.NoticeId,
                        principalTable: "SocietyNotices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EventChangeAudits",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Action = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    OldVersion = table.Column<Guid>(type: "uuid", nullable: true),
                    NewVersion = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventChangeAudits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EventChangeAudits_SocietyEvents_EventId",
                        column: x => x.EventId,
                        principalTable: "SocietyEvents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EventChangeAudits_Users_ActorUserId",
                        column: x => x.ActorUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ResidentActivityReports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReporterUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventId = table.Column<Guid>(type: "uuid", nullable: true),
                    CarpoolListingId = table.Column<Guid>(type: "uuid", nullable: true),
                    Reason = table.Column<int>(type: "integer", nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ReviewedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ResolutionNote = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ResidentActivityReports", x => x.Id);
                    table.CheckConstraint("CK_ActivityReport_Reason", "\"Reason\" BETWEEN 1 AND 8");
                    table.CheckConstraint("CK_ActivityReport_Target", "(\"EventId\" IS NOT NULL AND \"CarpoolListingId\" IS NULL) OR (\"EventId\" IS NULL AND \"CarpoolListingId\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_ResidentActivityReports_CarpoolListings_CarpoolListingId",
                        column: x => x.CarpoolListingId,
                        principalTable: "CarpoolListings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ResidentActivityReports_SocietyEvents_EventId",
                        column: x => x.EventId,
                        principalTable: "SocietyEvents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ResidentActivityReports_Users_ReporterUserId",
                        column: x => x.ReporterUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SocietyEventParticipations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SocietyEventParticipations", x => x.Id);
                    table.CheckConstraint("CK_Participation_Status", "\"Status\" BETWEEN 1 AND 2");
                    table.ForeignKey(
                        name: "FK_SocietyEventParticipations_SocietyEvents_EventId",
                        column: x => x.EventId,
                        principalTable: "SocietyEvents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SocietyEventParticipations_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ActivityImages_EventId",
                table: "ActivityImages",
                column: "EventId",
                unique: true,
                filter: "\"EventId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ActivityImages_NoticeId_ClientRequestId",
                table: "ActivityImages",
                columns: new[] { "NoticeId", "ClientRequestId" },
                unique: true,
                filter: "\"NoticeId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ActivityImages_NoticeId_DisplayOrder",
                table: "ActivityImages",
                columns: new[] { "NoticeId", "DisplayOrder" },
                unique: true,
                filter: "\"NoticeId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ActivityImages_StorageKey",
                table: "ActivityImages",
                column: "StorageKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CarpoolListings_OwnerUserId_ClientRequestId",
                table: "CarpoolListings",
                columns: new[] { "OwnerUserId", "ClientRequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CarpoolListings_Status_ExpiresAt_ListingType_ScheduleType",
                table: "CarpoolListings",
                columns: new[] { "Status", "ExpiresAt", "ListingType", "ScheduleType" });

            migrationBuilder.CreateIndex(
                name: "IX_EventChangeAudits_ActorUserId",
                table: "EventChangeAudits",
                column: "ActorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_EventChangeAudits_EventId_OccurredAt",
                table: "EventChangeAudits",
                columns: new[] { "EventId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ResidentActivityReports_CarpoolListingId",
                table: "ResidentActivityReports",
                column: "CarpoolListingId");

            migrationBuilder.CreateIndex(
                name: "IX_ResidentActivityReports_EventId",
                table: "ResidentActivityReports",
                column: "EventId");

            migrationBuilder.CreateIndex(
                name: "IX_ResidentActivityReports_ReporterUserId_CarpoolListingId",
                table: "ResidentActivityReports",
                columns: new[] { "ReporterUserId", "CarpoolListingId" },
                unique: true,
                filter: "\"CarpoolListingId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ResidentActivityReports_ReporterUserId_EventId",
                table: "ResidentActivityReports",
                columns: new[] { "ReporterUserId", "EventId" },
                unique: true,
                filter: "\"EventId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ResidentActivityReports_ReviewedAt_CreatedAt",
                table: "ResidentActivityReports",
                columns: new[] { "ReviewedAt", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SocietyEventParticipations_EventId_UserId",
                table: "SocietyEventParticipations",
                columns: new[] { "EventId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SocietyEventParticipations_UserId_Status",
                table: "SocietyEventParticipations",
                columns: new[] { "UserId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_SocietyEvents_OrganizerUserId_ClientRequestId",
                table: "SocietyEvents",
                columns: new[] { "OrganizerUserId", "ClientRequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SocietyEvents_Status_StartsAt_Category",
                table: "SocietyEvents",
                columns: new[] { "Status", "StartsAt", "Category" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ActivityImages");

            migrationBuilder.DropTable(
                name: "EventChangeAudits");

            migrationBuilder.DropTable(
                name: "ResidentActivityReports");

            migrationBuilder.DropTable(
                name: "SocietyEventParticipations");

            migrationBuilder.DropTable(
                name: "CarpoolListings");

            migrationBuilder.DropTable(
                name: "SocietyEvents");
        }
    }
}
