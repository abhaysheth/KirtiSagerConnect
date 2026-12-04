# Release 5 — Notices, Events and Carpool

Approved on 4 December 2026; implementation and handover completed by 5 December 2026. Release 4 is committed locally as de16687. Release 5 remains uncommitted and unpushed; no public deployment. No real user has been granted publisher permission automatically.

## Completed implementation and verification

| Phase | Delivered |
| --- | --- |
| 5.0 | Repository/baseline review; preserved and separately committed Release 4 |
| 5.1 | NoticePublisher role, current database authorization, transactional permission locks, grant/revoke audit and local maintenance commands |
| 5.2–5.3 | Notices API and responsive UI; categories, priorities, pins, expiry, archive/history, read/unread tracking, filters and publisher-only management |
| 5.4–5.5 | Resident/official Events, date/ownership rules, Going/Interested/withdrawal, atomic PostgreSQL capacity, cancellation/archive, contact consent, My Events/attending and publisher management |
| 5.6–5.7 | Carpool offers/needs, one-time/weekday schedules, Asia/Kolkata times, seats/cost-sharing information, required contact consent, filters, owner editing/closing/archival/recurring renewal |
| 5.8 | Three notice images/one event cover, replacement/reorder/retry workflows, four-module cleanup, private activity reporting/local takedown, Home summaries/cards and Profile shortcuts |
| 5.9 | Relational regression and migration preservation, frontend tests/builds, real browser journeys, security review and documentation |

Verification commands/results:

- Full solution Release build with `.artifacts/release5`: passed, zero warnings/errors, including CommunityMaintenance.
- Full backend test suite using KSC_TEST_PG_PORT/KSC_TEST_PG_PASSWORD for a disposable PostgreSQL 18.7 cluster: **53 passed, 0 failed**. InMemory alone is not relational verification.
- Angular production build: passed, 408.61 kB initial raw bundle. Angular tests: **35 passed across six files**.
- Real Chrome two-user desktop/390px-mobile journey: passed registration with synthetic SMS, local publisher grant/revoke, notice/photo publication and read count, dashboard summaries, event RSVP/withdrawal, recurring carpool/contacts, reporting/maintenance takedown, archived/anonymous image checks and Profile links. No page errors/horizontal overflow; screenshots inspected.
- Upgrade test starts at Release 4 with synthetic users/profiles/sessions/professions/vendors/recommendations/Marketplace content and images/Community posts/comments/reactions/reports/images, then applies Release 5 and verifies preservation. No user receives publisher permission from migration.

Forward migrations: `20261204132057_NoticePublisherPermission`, `20261204132529_SocietyNotices`, `20261204135558_SocietyEventsCarpoolAndImages`. Generated SQL reviewed: additive tables, indexes, constraints and role seed; no existing-row deletion. Existing applied migrations unchanged. Local PostgreSQL 19 development database was backed up as `before-release5-20261204-235625.dump`, then migrated after stopping the old cleanup worker. Release 5 API now runs on localhost:5107; Angular runs on localhost:4200. Production migrations were not applied.

Implementation files: Core PermissionChangeAudit/SocietyNotice/SocietyActivities entities and notice/activity DTOs; Infrastructure permission/notice/activity mappings, three migrations/snapshot, ActivityLocks, PublisherPermissionService, NoticeService, EventService, CarpoolService, ActivityImageService, ActivityReportService and shared cleanup; API Notices/Events/Carpool/Dashboard controllers, ActivityControllerBase, scoped ProblemDetails/DI; Angular activities service/forms/list/detail/styles/tests, Home/Profile/routes; maintenance console; backend notice/permission/activity/concurrency/image/migration tests; repository handover/security/API/database/architecture docs.

### Actual contract details and design adjustments

- Notices use Published/Expired/Archived as derived DTO states; ArchivedAt is the terminal stored flag and ExpiresAt enforces expiry. PATCH notice status accepts the version and archives. PermissionChangeAudit is separate from typed NoticeChangeAudit/EventChangeAudit tables, preserving concrete foreign keys instead of a polymorphic content audit.
- A single ActivityImages table has exactly one NoticeId/EventId foreign key, target-specific slot constraints and private keys. It represents both new image modules; shared cleanup checks it plus both older module tables. Invalid image bytes return the established storage service's 400 response, while the request-body limit may return 413.
- GET /events/manage supports current publishers managing official content. Event time/venue lock remains once any Going response has occurred, even after withdrawal, avoiding silent schedule changes. Capacity counts exclude Interested and do not auto-enroll the organizer. Status changes and all content/photo edits share the event lock with RSVP.
- Carpool browse sorts by computed next scheduled local date/time, then ID; owner history sorts newest. Recurring weekday bits use Sunday=1 through Saturday=64. Expiry is evaluated on every access. No automatic booking, seat reduction or payments.
- Publisher grants/revocations and official writes share the publisher lock; target locks serialize content changes. Existing Community maintenance commands remain compatible. New `activities list/archive/close` handles private resident-event/carpool reports without exposing a resident report-reading API.
- Dashboard uses one authenticated summary HTTP request for count, important notice, next event and capability. Failure leaves navigation usable. Form create/upload retries retain identifiers in memory; leaving the form discards unsaved drafts. No private PWA cache or push delivery.

### Known limits and remaining rollout work

No incomplete Release 5 implementation phase or failing test remains. Notice publishing still requires the owner to deliberately grant a chosen account through the local command; this is not assigned automatically. Contacts are explicitly shared on details, attendee identities are not exposed, and mobile verification does not verify residential membership. Same-day return times only, HEIC conversion required, no PDFs, no payments/private chat/push or full Admin Panel.

Operational work remains unverified: previously exposed credential rotation, real SMS delivery, HTTPS/public hosting, physical installed iOS PWA, resident-access checks, backup operations/report-review cadence, and distributed rate limits/shared storage for multiple instances. Rate limits are per API process. Local database is PostgreSQL 19; deployment compatibility was verified against disposable PostgreSQL 18.7. No public deployment or Release 6 work.

The following sections retain the approved proposal and intermediate evidence; the completed handover above supersedes prospective/historical statements.

## Baseline and evidence

### Implementation checkpoint

Release 4 commit: de16687 (local only). Initial Release 5 changes: Core permission audit and notice entities/DTOs; Infrastructure permission/notice services and mappings; API notice controller and scoped error handling; maintenance publisher subcommands; permission/notice acceptance tests. New migrations: 20261204132057_NoticePublisherPermission and 20261204132529_SocietyNotices. Generated forward SQL under ignored .artifacts/release5-forward.sql; no live database migration or permission assignment performed.

Checks run: full solution Release build passed with zero warnings/errors; dotnet test passed 43 tests using the default InMemory fixture; Angular production build passed and 22 existing frontend tests passed. These are not PostgreSQL concurrency/upgrade results. Initial notice HTTP testing caught incorrect property-targeted record validation annotations; corrected them and reran successfully. The tests exercise default-denied publication, grants/repeated grants/revocation/inactive users, notice create retries, read retries/unread counts, cross-user write rejection and expiry.

This is an initial backend checkpoint, not completed Release 5. Remaining: PostgreSQL 18 permission/concurrency/upgrade checks, additional notice lifecycle/filter tests, private images, all new Angular screens, Events, Carpool, extended reporting, dashboard/profile integration and full browser/regression handover. Existing running Release 4 application has not been switched to incomplete Release 5 code. Implementation approval continues to cover the remaining phases.

Actual Git HEAD is f3896cc (Release 3). Release 4 remains modified/untracked: Community entities/contracts, services/controllers, migration 20261204050027_ResidentCommunity and snapshot, Angular Community screens/tests, Home/Profile/routes, shared cleanup, maintenance console, backend tests, solution and documentation. Preserve these changes. No remote fetch or new database inspection was needed for this planning review.

Reviewed AGENTS.md, README, progress, Releases 2–4, architecture/database/API/security documentation, session validation, registration role assignment, maintenance command, shared cleanup and Home/Profile source. Release 4 source and migration are present. Its recorded verification is 40 PostgreSQL 18.7 backend tests, 22 Angular tests, both builds and desktop/mobile Chrome acceptance passing; local migration was recorded as applied after backup. These are previous verification results, not tests rerun in this planning pass. Full regression will run during approved implementation.

Only this proposal is added in this review. Existing release documentation remains an implementation record until approval.

## Permission and maintenance design

Reuse Roles/UserRoles and seed a fixed NoticePublisher role through a new migration, with no user assignments. Registration continues assigning Resident only. No HTTP endpoint or registration/profile field can grant permissions. A fresh database check follows active-session validation on every official-content mutation; never authorize from Angular state or a long-lived cached claim. Revocation blocks subsequent protected requests, including edits, image changes and official-event lifecycle actions. Use a shared per-user permission transaction lock for grants/revocations and official writes, checking permission inside the transaction so concurrent changes have a defined order.

Extend tools/CommunityMaintenance with explicit subcommands, retaining existing list/archive/close compatibility. Proposed permission commands: publisher grant USER_UUID --reason-file PRIVATE_FILE, publisher revoke USER_UUID --reason-file PRIVATE_FILE, and publisher list. Authorization is possession of the owner-controlled host and private database credential, not a resident role or supplied actor name. Capture the actual OS account/domain as ActorIdentity; audit target UserId, role, Grant/Revoke, UTC timestamp, reason and whether membership changed. Change and audit commit atomically. Repeated commands have no duplicate membership effect but record their no-op outcome. This is an operational audit, not tamper-proof against a database administrator. Restrict terminal/database access and do not print mobiles, credentials or reasons unnecessarily. No particular user is automatically promoted.

Proposed policy: any current publisher may manage all official notices and official events, allowing continuity after another publisher loses permission. Original PublisherUserId/OrganizerUserId remains unchanged; record last editor and privileged changes in an append-only application audit. Former publishers retain own historical visibility but cannot manage official content. Resident events remain organizer-only except local maintenance takedown. Official/resident event type is immutable after creation. Do not create a broader administrator capability.

## Entities and relationships

Use GUID IDs, restrictive User foreign keys, UTC audit timestamps and GUID optimistic concurrency versions. Fixed enums cover the categories/types/priorities specified in the brief. All create requests use unique (author, clientRequestId) plus canonical request hash; same-key changed content returns 409.

| Entity | Data and constraints |
| --- | --- |
| PermissionChangeAudit | ActorIdentity, target User FK, role, action, occurredAt, reason, changed flag; no resident API |
| OfficialContentAudit | Actor User FK, notice/event target FK (exactly one), action, timestamp, old/new version; no private payload copies |
| SocietyNotice | Publisher User FK, category, title(120), description(3000), priority, pinned, Published/Archived, published/created/updated/archived timestamps, optional expiry, version, request key/hash, last editor |
| SocietyNoticeRead | Notice and User FKs, ReadAt; unique (NoticeId,UserId) |
| SocietyNoticeImage | Notice FK, private key/MIME/size/order, upload key/hash; unique notice/order 0–2 and notice/request key |
| SocietyEvent | Organizer User FK, immutable Resident/Official type, category, title(120), description(3000), venue(200), start/end/deadline, optional capacity, contact choice, Published/Cancelled/Archived, timestamps/version/request key/hash/last editor |
| SocietyEventParticipation | Event and User FKs, Interested/Going, created/updated; unique (EventId,UserId) |
| SocietyEventImage | Event FK and private image metadata; one unique cover per event; upload key/hash |
| CarpoolListing | Owner User FK, OfferRide/NeedRide, OneTime/Recurring, pickup/destination(200 each), optional local departure date, local departure/return time, weekday mask, timezone, seats, cost-sharing choice, description(3000), contact choice, status, expiry/audit timestamps/version/request key/hash |
| ResidentActivityReport | Reporter FK, exactly one resident Event or Carpool FK, reason/description, created/reviewed timestamps and private review note; filtered unique reporter/target indexes |

Indexes cover owner/history, notice visibility/expiry/priority/publication, event status/start/category, carpool status/expiry/type/schedule, read lookup and participation counts. Add database checks for enums, trimmed required text, positive capacity/seats, image slots, date ordering and mutually exclusive schedule fields. No changes to applied migrations. New forward migrations grouped by permission, notices, events and carpool; review SQL and upgrade synthetic Release 4 records on PostgreSQL 18 before local application after backup.

## Notice rules

Publish immediately; expiry optional and strictly after publication. Active means Published and ExpiresAt absent or greater than now, checked in queries without a worker. Archive is terminal. Publishers can inspect history and extend expiry on an unarchived notice; ordinary readers see active notices only. Private image visibility follows its notice.

Order pinned first, then Urgent/Important/Normal, then published time descending and ID. Search title/description; category/priority filters. Unread count includes only currently active notices with no reader row. PUT read is idempotent and requires visible detail; opening detail triggers it after a successful fetch. Edits do not reset read state; publish a new notice for a new announcement requiring renewed attention. No per-resident read lists or receipts exposed to publishers. Dashboard selects the highest-priority latest active Important/Urgent notice, or null. Urgent is an in-app label, not an emergency delivery guarantee. Defer PDFs entirely.

## Event rules

Residents publish their own resident events; official creation requires NoticePublisher. Organizer contacts default None; Call/WhatsApp/Both explicitly shares the registered number on details only. Participant identities and contact data are never returned; responses contain aggregate counts and the current user's choice.

Require start in the future on creation; optional end must be later, deadline no later than start, capacity positive (proposed maximum 10000). Store instants in UTC and show Asia/Kolkata labels. If no end is supplied, classify as past at start; with an end, ongoing means start <= now < end. Upcoming is now < start. Only Published events accept RSVP before both start and any deadline. Withdrawal remains allowed for Published/Cancelled events, including after deadline; history otherwise retains participation.

Serialize RSVP, capacity edits, cancellation and archival under the same event transaction lock. Count Going inside that lock, enforce capacity, then upsert the unique user/event row. Interested uses no seat; repeated Going uses no additional seat; Going-to-Interested releases one. Organizer is not automatically counted and may RSVP under the same rules. Reject reducing capacity below current Going count. Counts and myParticipation return together.

Edit upcoming Published events only; cancellation is terminal except archival. Keep cancelled details visible with a clear banner, especially to attendees. Past events remain browsable; archive hides from ordinary access and retains organizer/publisher history. Proposed restriction: after any Going RSVP, freeze start/end/venue; organizer must cancel and publish a replacement to change these because this release sends no notifications. Descriptions and other eligible fields remain editable. No automatic RSVP transfer.

## Carpool rules

Store recurring schedules as DateOnly/TimeOnly semantics with weekday bitmask and Asia/Kolkata timezone; convert one-time local departure to UTC expiry on the server. Require a future departure for one-time creation; no weekdays for one-time, no departure date for recurring, and at least one recurring weekday. ReturnTime is optional and must be later than departure on the same local day; overnight/multi-day returns are deferred and the form explains this limit. Return details are informational, not a separate booking.

Require seats 1–8 (Available seats for offers, Requested seats for needs). Cost-sharing choices NotSpecified/NoContribution/DiscussWithOwner; no amounts or payments. Contact starts unselected and publication requires explicit Call/WhatsApp/Both consent. Show registered number only in authorized details. Do not add exact flat information, identity documents, vehicle identifiers or verification badges.

One-time expiry is departure instant. Recurring expiry is now plus configured Carpool:ExpiryDays (default 30, allowed 1–365). Active browsing always filters effective expiry; historical status remains available to owners. Active entries may be edited or Closed/Archived; Closed/Expired can be Archived. Only expired recurring entries can renew, preserving CreatedAt and moving expiry forward. Closed/Archived are not renewable; no one-time renewal. All writes use versions. No booking, seat decrement, tracking or automatic matching.

## API proposal

All paths below are under /api/v1 and require active cookie authentication, no-store and existing CSRF mutation header/restricted CORS. Reject unknown fields and never accept owner IDs. Use scoped ProblemDetails consistent with Community without changing older contracts. 400 validation, 401 invalid session, 403 missing publisher capability/CSRF, 404 unavailable record, 409 stale version/capacity/retry conflict, 413 size, 415 image format, 429 rate limit.

| Routes | Contract |
| --- | --- |
| GET /notices, /notices/{id}, /notices/unread-count | Active list/detail/count; list q/category/priority/read filters |
| GET /notices/manage | Current publishers' bounded history and management list |
| POST /notices; PUT /notices/{id}; PATCH /notices/{id}/status | Create; edit including pin/expiry; archive; permission enforced throughout |
| PUT /notices/{id}/read | Idempotent read receipt; no supplied user ID |
| GET /events, /events/{id}, /events/mine, /events/attending | Search/category/type/upcoming/ongoing/past/status; attending defaults Going with optional Interested |
| POST /events; PUT /events/{id}; PATCH /events/{id}/status | Create/edit/cancel/archive; immutable event type, owner/publisher authorization |
| PUT /events/{id}/participation; DELETE same | Interested/Going upsert or withdrawal; returns counts/current choice |
| GET /carpool/listings, /{id}, /mine | Pickup/destination search, listing/schedule filters, owner history |
| POST /carpool/listings; PUT /{id}; PATCH /{id}/status; POST /{id}/renew | Conditional fields, lifecycle/version checks and owner enforcement |
| POST /events/{id}/reports; POST /carpool/listings/{id}/reports | Private idempotent receipt; resident events only; no automatic removal |
| GET /dashboard/summary | One request for unread count, important notice, next upcoming event and current capabilities |

Notice image routes /notices/{id}/images and event routes /events/{id}/images follow Community's POST multipart (file/version/request key), authorized GET and DELETE with version; notices additionally PUT image order. Event replacement preserves existing cover until new upload succeeds. New/updated resources return version, safe display names, canEdit/canManage hints and permitted fields only. List cards omit phone numbers.

List page size defaults 12, caps 50; page bounds 1–10000. Every sort includes ID: notices priority/published, events start (ascending upcoming, descending past), carpool next departure occurrence then ID. My history sorts created descending. Query lengths bounded and text parameterized. Proposed hourly per-user limits: create 10/module, other content/image writes 30/module, RSVP 120, read markers 300, reports 10; retain documented single-process limitation. Dashboard returns at most one notice/event, no participant lists.

## Angular and integration

Add lazy authenticated Notices feed/detail and publisher create/edit/manage; Events feed/detail/create/edit/My Events/Events I'm Attending; Carpool feed/detail/conditional create/edit/My Rides. Consistent Material controls, typography, spacing, mobile cards, status badges, focus/error/empty/loading states and + on creation buttons. Matched navigation actions share styling. Keep the exact Resident profession label and existing Home/Profile contributions. Show official/resident event badges and publisher actions from current capabilities, with graceful refresh on 403.

Home replaces Notices placeholder with Society Notices, adds Events/Carpool cards and a compact summary region using one endpoint. Summary failure must not hide existing navigation or force logout. Refresh after notice reads and relevant mutations; no background push/polling promise. Profile adds the three requested shortcuts and publisher-only Manage Notices. No unrelated redesign. Preserve static-only PWA caching and offline-session retry. Unsaved forms stay in memory, reuse create/upload request keys after partial failures, and explain that leaving discards drafts.

## Shared images, reporting and operational risks

Before any new uploads are enabled, expand PrivateImageCleanup to check Marketplace, Community, Notices and Events references, including archived rows. Deploy matching schema before starting the new cleanup worker, and stop old workers before accepting new-module uploads: an old two-module worker could otherwise delete valid new files. Reuse secure decoding, orientation correction, metadata stripping, private storage, 24-hour orphan grace and random keys; three notice images, one event cover, 5 MB each, no carpool images. Keep HEIC conversion guidance and no public URLs. Test cross-module retention and failure/retry races.

Extend the maintenance console with explicit event/carpool report commands backed by new typed report rows and shared target locks; retain existing Community behavior. Owner archival preserves records, cancels visibility and blocks subsequent writes. Report reasons, reporters and review notes remain private. Ordinary reporters cannot review, revoke roles or hide content. For publishers' official content use the controlled maintenance route if emergency archival is needed; no admin UI.

Security review focuses on self-promotion/mass assignment, permission revocation races, capacity oversubscription, timezone/expiry boundaries, contact/participant leakage, unsafe uploads/cleanup, private caching and lost create responses. Preserve no-store, safe text rendering, sessions/ownership, concurrency and bounded queries. Mobile verification still does not prove residence. Keep credential rotation, real SMS, HTTPS, installed iOS PWA, access verification, database/image backups and operational review cadence explicitly unverified. No public deployment, payments or external notification services.

## Phases and verification gates

1. 5.0: baseline/source review (this proposal); preserve uncommitted Release 4. Commit/push only upon separate explicit instruction.
2. 5.1: permission seed, audits, maintenance subcommands and revocation/self-assignment tests.
3. 5.2: notice schema/API/read tracking and authorization/expiry/unread tests.
4. 5.3: notice Angular screens and permission/read-state tests.
5. 5.4: events/schema/API and concurrent PostgreSQL capacity, deadline, lifecycle and privacy tests.
6. 5.5: event Angular screens, RSVP/error handling and form tests.
7. 5.6: carpool schema/API, schedule/expiry/renewal/ownership tests.
8. 5.7: carpool Angular forms/lists and conditional-field tests.
9. 5.8: enable tested image integration only after shared cleanup upgrade; reporting/maintenance and Home/Profile integration.
10. 5.9: full regression, builds, PostgreSQL 18 upgrade preservation and concurrent acceptance, desktop/mobile browser journeys, security review and documentation/handover. No Release 6 work.

After significant phases run both builds and relevant backend/frontend suites; record actual changed files, migrations, commands, results, issues and remaining work. Exercise all supplied test requirements, retain Release 1–4 suites, test real relational invariants on disposable PostgreSQL 18 and preserve synthetic existing rows through the upgrade. Inspect mobile layout/keyboard accessibility and API/image authorization with different users. Never run fixtures against resident data. Back up local development data before approved migration application; production migrations remain separately restricted.

## Decisions requested

Approve the full phased implementation with these proposed policies: reuse NoticePublisher role managed only locally; all current publishers manage official content with auditing; existing read markers survive edits; official event type immutable; start/venue/end frozen once Going RSVPs exist; optional event end means past from start; recurring rides expire after 30 days and only expired recurring rides renew; return journeys same-day only; seats 1–8; private resident-event/carpool reporting; images only, PDFs deferred.

Release 4 and Release 5 commit/push remain separate actions requiring explicit approval. No actual publisher grant is requested as part of implementation; the owner chooses the target account later through the local command.
