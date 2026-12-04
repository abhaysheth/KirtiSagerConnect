# Security and operations — Releases 3–5

## Release 5 publisher permission and operations

Ordinary registration grants Resident only. NoticePublisher is seeded without assignments and is checked against current database membership and active-user state on every official notice/event write, including photos. Former publishers cannot manage their own official content after revocation; current publishers may manage all official content. Official/resident event type cannot change. No permission-management HTTP API exists; UI visibility is only a convenience.

Use the existing owner-controlled private terminal/database credential. Identify the intended User UUID privately; never hardcode a mobile administrator. Commands capture the actual OS account/domain, target, action, UTC time, reason and changed/no-op result in PermissionChangeAudits. Role change and audit commit together. This audit is not tamper-proof against a database administrator.

```powershell
dotnet run --project tools/CommunityMaintenance -- publisher list
dotnet run --project tools/CommunityMaintenance -- publisher grant USER_UUID --reason-file PRIVATE_REASON_FILE
dotnet run --project tools/CommunityMaintenance -- publisher revoke USER_UUID --reason-file PRIVATE_REASON_FILE
```

Supply ConnectionStrings__DefaultConnection externally and protect reason files/terminal output. Grant requires an active target; revocation also works for inactive targets. Repeated operations are audited without duplicate membership. Permission and official-write transactions acquire the same publisher lock before the content lock; grants/revocations cannot race past the authorization check. Content edits and image mutations produce typed NoticeChangeAudits/EventChangeAudits with actor/action/time/version, without copying private content into logs.

Notices track only each resident's own read state; no reader lists are exposed. Edits preserve read markers. Expiry and archival are enforced in queries without a worker. Events return aggregate counts/current-user participation only, never participant identities/phones/flats. Contacts default None for events; carpool publication requires explicit Call/WhatsApp/Both. These choices expose the registered mobile on detail pages only.

RSVP/capacity edits/cancellation/archival use one PostgreSQL event lock. Going consumes one place; Interested does not. Unique event/user records and idempotent PUT/DELETE prevent duplicate seats. The first Going locks venue/time for later edits, including after withdrawal. Carpool expiry is checked on reads/mutations, uses Asia/Kolkata schedules, and does not represent reservations or driver verification.

All new routes require active sessions, mutation header/CORS checks, no-store/nosniff, bounded filters/pages and version checks. Unknown JSON ownership/permission fields are rejected. Plain-text rendering prevents supplied HTML execution. Per-user hourly limits: events/carpool 10 creates, 30 other writes/images, 120 RSVP changes and 10 reports; notices 10 POSTs, 30 other writes and 300 read marks. All limits are local to one API process.

### Activity reports

Residents can report visible resident events and rides. Reports are private and idempotent per user/target; they do not automatically hide content. The existing Community commands remain unchanged. New commands:

```powershell
dotnet run --project tools/CommunityMaintenance -- activities list
dotnet run --project tools/CommunityMaintenance -- activities archive REPORT_UUID PRIVATE_NOTE_FILE
dotnet run --project tools/CommunityMaintenance -- activities close REPORT_UUID PRIVATE_NOTE_FILE
```

List returns up to 50 pending reports without reporter identity. Inspect the target using its authenticated detail screen, record a 1–900-character private review note, then archive or close. The target lock is shared with application writes; review updates the version and preserves history/image references. Already-reviewed reports are rejected. Verify takedown from another resident session. Official content can be managed by a deliberately granted current publisher; this does not introduce a general administrator UI.

### Four-module image cleanup and rollout order

ActivityImages stores notice/event references with an exclusive target constraint, three notice slots and one event cover. Existing private processing limits and metadata removal apply. Cover replacement commits a new reference before old bytes become eligible for delayed cleanup. A same-key image retry must match its content hash. Reordering preserves image identities; archive retains references.

PrivateImageCleanup must check MarketplaceListingImages, CommunityPostImages and ActivityImages (both Notices and Events), including archived records. Stop old application/worker instances before enabling new uploads; an old two-module cleanup worker cannot recognize new references. Back up database and private images, apply forward schema, start the new application/worker, and verify private access. No public URLs, generic file uploads, PDFs or external storage providers were added.

Release 5 verification: 53 tests passed against disposable PostgreSQL 18.7, 35 frontend tests, both builds and real desktop/mobile browser acceptance including local permission revocation and report takedown. Local development database was backed up/migrated. Production credential rotation, real SMS/HTTPS, installed iOS PWA, membership verification, backup/report operations and multi-instance coordination remain rollout tasks, not completed certifications.

## Community security and reports

All Community routes validate an active session and user. Cookie mutations require X-KSC-Request: 1 and restricted CORS. Community returns ProblemDetails; earlier endpoint response contracts are preserved. Server DTOs reject unknown ownership fields. No-store and nosniff apply to Community JSON and photos.

Post contacts default to None. Only explicit Call/WhatsApp/Both consent exposes the registered mobile on detail responses; feed/comment responses contain no phone or exact residence. Author names come from the existing resident profile. Resolved posts remain readable; archived posts/comments/images are inaccessible to other residents. Only comment authors edit/remove their comments, including on posts they do not own. Removed parents retain replies and use redacted placeholders.

Post-scoped PostgreSQL advisory locks serialize lifecycle-sensitive changes, comments, likes and photos. GUID version checks reject stale writes. Unique request keys and hashes prevent duplicate posts/comments/images on matching retries; mismatched retry payloads return 409. Likes use a unique (post,user) key and idempotent PUT/DELETE.

Community photographs reuse the existing decoder and private storage root, with three slots (0–2) instead of five. Shared cleanup checks BOTH MarketplaceListingImages and CommunityPostImages before deleting an orphan older than 24 hours. Apply the new schema before activating the updated worker. Back up the database and shared private directory together.

Per-user limits per hour in one API process: 10 new posts, 30 other post writes, 60 comment writes, 120 like changes, 30 image writes and 10 reports. Invalid submissions may consume capacity. Multi-instance deployment needs coordinated limits. Report reasons/descriptions and reporter identity are not exposed in ordinary post/comment responses; reports do not automatically hide content.

### Owner-operated report review and takedown

Use a trusted private terminal on the owner-controlled host. Supply ConnectionStrings__DefaultConnection externally; never put credentials into command arguments, source control or screenshots. Restrict access to the terminal, output and note files.

1. Review up to 50 oldest unreviewed reports:

   `dotnet run --project tools/CommunityMaintenance -- list`

2. Inspect the target via its authenticated Community detail screen. Save a concise review decision (maximum 990 characters) in a private UTF-8 note file outside Git.
3. To archive the reported post/comment and record the decision:

   `dotnet run --project tools/CommunityMaintenance -- archive REPORT_UUID PRIVATE_NOTE_FILE`

   To record review without content removal, use `close` instead of `archive`.

4. Verify visibility from a different resident session. Post archival hides its detail/comments/photos; comment archival shows a removed placeholder and preserves replies. Record follow-up evidence privately.

The command uses the private database connection, shares the post lock with application writes, updates concurrency versions and stores ReviewedAt/ResolutionNote. Already reviewed reports are rejected. It exposes no web admin endpoint, prints no connection credentials and retains historical rows/image references. The two-user synthetic browser acceptance journey exercised report submission, this command and subsequent 404 visibility checks.

Before resident rollout, define who reviews reports, how frequently and how urgent issues are escalated. Local implementation does not establish an operational response guarantee or automated moderation.

## Authentication and privacy

Marketplace categories, lists, details, mutations and photographs all validate the existing cookie session and active user. Ownership comes from that session, never request JSON. Unknown input properties are rejected. Other residents cannot retrieve completed, expired or archived listings or their images; owners retain historical access. No flat/block/profile details are included in Marketplace DTOs.

Phone inputs are normalized to E.164. Contact and display-name visibility is explained before publication. Angular renders descriptions as text, and phone/WhatsApp targets use normalized values. Mobile verification does not establish residential membership.

OTP consumption and attempt updates run under a PostgreSQL transaction and challenge-specific advisory lock. A six-request concurrency test establishes single successful reuse on PostgreSQL 18. A network/server failure during startup goes to a retry screen; only 401 establishes an invalid session. API responses use no-store. The service worker contains only static build assets, no data groups, and excludes /api navigation fallbacks.

Marketplace mutations require X-KSC-Request: 1, including multipart uploads. This non-simple header requires CORS preflight; only configured frontend origins are allowed with credentials. Keep Cors:AllowedOrigins restricted to actual trusted origins. SameSite=Lax is retained as an additional cookie protection. Authentication and directory contracts remain compatible with Release 2.

## Files and dependencies

SkiaSharp 4.152.3 and the matching Linux native asset package are MIT-licensed. Actual decoding must identify JPEG, PNG or WebP. Reject empty/corrupt/animated content, inputs over 5 MB, dimensions over 10000 pixels or decoded area over 20 megapixels. Decode pixels, apply source orientation, draw onto a fresh surface, resize the longest side to at most 2000 and encode JPEG. Source metadata, including EXIF/GPS, is not copied. HEIC is intentionally unsupported with a clear conversion message.

Storage keys are generated 32-digit GUIDs plus .jpg; path operations reject any other shape. Storage defaults outside the application directory. Never configure a directory exposed by a web server, static-file handler, share or CDN. Back up the database and private image directory together. Restrict filesystem access to the API service account.

Image mutations serialize through per-listing PostgreSQL advisory locks and check the listing version. The database also limits ordering slots to 0–4 with a unique listing/slot key. Reordering is transactional. Failed reference writes remove the staged file. Deletion removes references first; hourly reconciliation removes unreferenced files older than 24 hours and retries on subsequent runs. Archived listing photos remain referenced as history.

Creation and upload each allow 30 submissions per resident per hour in this API process. Multipart requests are capped at 6 MB; actual image content at 5 MB. This is a single-instance deployment policy; a multi-instance rollout needs coordinated rate limits and shared private storage. No paid dependency or external storage service was introduced.

## Credentials and production prerequisites

Previously shared local database credentials and the historical OTP signing key require owner rotation wherever reused. Their values are deliberately omitted. Rotating an OTP key invalidates outstanding challenges. Existing session tokens are separately stored as hashes.

Tracked settings contain no database password, OTP signing key or SMS credentials. Test credentials are generated or supplied externally. Development OTP output is available only when both Development and Sms:UseDevelopmentSender are enabled. Do not enable it for resident rollout or capture those codes in public logs.

Before resident rollout: rotate exposed values, configure real SMS and confirm handset arrival, host over HTTPS, review CORS, protect/back up private storage, and test installed iOS PWA behavior on a physical device. These are not certified by automated local tests.

## Temporary emergency content takedown

No resident admin panel or approval workflow exists. The sole owner can perform an emergency archive using a trusted PostgreSQL administrative connection:

1. Record a private incident note containing the report, validated listing UUID, reason and UTC time. Do not put resident contact details or photographs in Git.
2. Back up the database. Inspect only the reported row. Check its identity before modifying it.
3. Run the following transaction with the validated UUID substituted. Review the returned row count; commit only when exactly the intended listing was affected. Otherwise roll back.

```sql
BEGIN;
SELECT "Id", "Title", "Status"
FROM "MarketplaceListings"
WHERE "Id" = 'LISTING_UUID'::uuid FOR UPDATE;

UPDATE "MarketplaceListings"
SET "Status" = 5, "UpdatedAt" = now(), "Version" = gen_random_uuid()
WHERE "Id" = 'LISTING_UUID'::uuid
RETURNING "Id", "Status";
-- COMMIT only after checking the result; otherwise ROLLBACK.
```

4. Verify from another signed-in resident session that the listing and photo URLs return 404. Record verification in the private incident note. The owner still has historical access; ordinary API endpoints cannot unarchive.
5. Preserve evidence and references. Do not delete residents, listings or photos as part of this procedure.
