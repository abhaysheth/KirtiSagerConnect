# Security and operations — Releases 3 and 4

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
