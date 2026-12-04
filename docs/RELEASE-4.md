# Release 4 — Community

Approved 4 December 2026. Release 3 was committed and pushed to main as f3896cc before beginning Release 4. Implementation includes the recommended private reporting mechanism and consent defaults.

## Implementation handover

Source-control update: Release 4 was committed locally as de16687, authored by Abhay, before Release 5 work. It has not been pushed. Earlier statements below about its uncommitted state describe the original handover.

All phases 4.0–4.9 are implemented in the working tree. Community supports all six types; immediate publication; private-by-default contacts; feed/search/type/status filters and pagination; post editing, resolution/reopening and archival; one-level paginated comments/replies; removed-comment placeholders; idempotent likes; private images; reports; and a local owner maintenance command. Home and Profile navigation preserve all prior modules.

Forward migration: 20261204050027_ResidentCommunity. Adds CommunityPosts, CommunityComments, CommunityPostImages, CommunityPostReactions and CommunityContentReports, with explicit foreign keys, enum/lifecycle/content checks, concurrency versions, bounded image slots and unique request/reaction/report keys. Existing migrations were not modified.

Local activation on 4 December 2026: created a private pg_dump backup under LocalApplicationData/KirtisagarConnect/backups, then successfully applied the additive Community migration to the existing development database. Existing data was not reset.

Verification on 4 December 2026:

- Complete .NET solution build: passed, zero warnings and errors, including CommunityMaintenance.
- Angular production build: passed.
- Backend: 40 tests passed on disposable PostgreSQL 18.7. The earlier default InMemory run passed 39 tests before the relational upgrade test was added; InMemory does not establish PostgreSQL-only behavior.
- Frontend: 22 tests passed across five test files.
- Chrome: a two-user desktop/390px-mobile journey passed post/photo creation, contact consent, like, comment/reply, archived parent with retained reply, resolve/reopen, report submission, maintenance-command archival, archived post/photo privacy and My Posts. No horizontal overflow or browser page errors; screenshots inspected.
- Upgrade test preserved synthetic users, resident profiles, sessions, professions, vendors, recommendations, Marketplace listings and image references. Shared-cleanup tests retained referenced files from both modules.

Implementation files: Core Community entities/DTOs; Infrastructure Community configuration/migration, post/comment/reaction/report service, image service and shared PrivateImageCleanup; Api CommunityController, ProblemDetails middleware and ResidentSession helper; Angular Community service/feed/details/form/comment components and tests; backend Community/Migration tests; tools/CommunityMaintenance; Home/Profile/routes; documentation. The existing cleanup worker now calls shared reconciliation, while the Marketplace cleanup entry point delegates to it for compatibility.

Operational details: post content UpdatedAt is not changed by likes or status transitions. Comment and post retry identifiers persist within the form's retry workflow; image retries reuse the same selected-file key. Uncertain publish responses must be retried with the original content, and known published IDs are reused after upload failures. Leaving/reloading a form discards unsaved text and selected files; no private drafts are cached by the PWA.

Resolved discussions allow reading and likes; new/edited comments remain closed until reopening, while authors can remove their own comments. Archived comments retain their stored content for the owner's operational records but APIs return placeholders without that content/name. Post authors cannot alter another person's comment.

Known limitations and rollout tasks: single-instance in-memory rate limits, HEIC conversion required, no automated moderation/notifications, owner must operate report review, real SMS/HTTPS/physical installed iOS PWA remain unverified, and exposed credentials still require owner rotation. No public deployment or production migration was performed. Release 4 is not committed or pushed.

The design sections below record the approved plan. Current delivery/verification above supersedes their prospective wording.

## Baseline and inspection

Actual Git state: main at bfd0fbd, "Add resident profession and vendor directories with authentication fixes". The local origin/main tracking reference points to the same commit; no remote fetch was performed. Release 3 exists as modified and untracked files and has not been committed in this checkout. Preserve all of it. No commit, push or deployment is authorized by this proposal.

Reviewed AGENTS, README, progress, Release 2/3, architecture/database/API/security documents, session validation, Marketplace controller/image services, local storage, cleanup worker, service-worker configuration and Angular navigation. The prior Release 3 verification record reports 27 backend tests on PostgreSQL 18.7, 12 Angular tests, both builds and a desktop/mobile Chrome journey passing. These are prior results, not tests rerun during this planning pass.

Home and Profile remain the navigation structure. Profile currently links to My Marketplace Listings. My professions and My Vendor Recommendations exist in their respective directories; preserve them and add Profile shortcuts alongside My Posts.

## Reuse and required changes

- Reuse ISessionService, active-user validation and sliding-cookie renewal. Extract a small shared protected-controller filter for Marketplace/Community without changing existing authentication contracts.
- Reuse IFileStorageService and LocalFileStorageService, SkiaSharp decoding, orientation correction, metadata stripping, random keys, 5 MB/20-megapixel input limits and JPEG output. Retain existing storage paths/configuration compatibility.
- Replace Marketplace-only orphan reconciliation with shared private-image reconciliation. It must consult both MarketplaceListingImages and CommunityPostImages before removing anything. Retain the 24-hour grace period and failure retries. Land this before enabling Community uploads.
- Reuse Angular auth guards, mutation header interceptor, Material buttons, typography, responsive panels, image-preview behavior and API no-store/nosniff headers.
- Existing APIs use an ErrorResponse envelope, not ProblemDetails. New Community endpoints will return application/problem+json with type, title, status, detail, instance and stable code/validation errors. Scope that change to Community so existing clients/tests remain compatible.

## Proposed entities

All identifiers are GUIDs; timestamps are UTC DateTimeOffset. Foreign keys restrict cascading destructive deletion. Display names are read from ResidentProfile rather than copied.

| Entity | Fields and constraints |
| --- | --- |
| CommunityPost | Id; AuthorUserId → User; PostType enum; Title(120); Description(3000); ContactPreference enum default None; Status enum default Active; CreatedAt; UpdatedAt; ResolvedAt?; ArchivedAt?; ConcurrencyVersion GUID; ClientRequestId GUID; RequestHash(64). Unique (AuthorUserId, ClientRequestId). Index (Status, CreatedAt, Id), (PostType, Status, CreatedAt, Id), (AuthorUserId, Status, CreatedAt, Id). |
| CommunityPostImage | Id; CommunityPostId → post; StorageKey(40) unique; ContentType(30); FileSize; DisplayOrder 0–2; CreatedAt; ClientRequestId GUID. Unique (post, order) and (post, request ID). Positive size and safe content-type constraints. |
| CommunityComment | Id; CommunityPostId → post; AuthorUserId → User; ParentCommentId? → comment; Content(1000); CreatedAt; UpdatedAt; IsArchived; ConcurrencyVersion GUID; ClientRequestId; RequestHash(64). Unique (author, request ID). Index (post, parent, created, id). Composite parent FK ensures parent belongs to the same post; service rejects a parent that is itself a reply. |
| CommunityPostReaction | Id; CommunityPostId → post; UserId → User; CreatedAt. Unique (post, user); indexed post count lookup. Removing a reaction removes that association, not post/comment history. |
| CommunityContentReport (recommended, approval needed) | Id; ReporterUserId → User; CommunityPostId? → post; CommunityCommentId? → comment; Reason enum; Description?(1000); CreatedAt; ReviewedAt?; ResolutionNote?(1000). Exactly one target FK must be set. Filtered unique indexes on (reporter, post) and (reporter, comment) prevent duplicate reports. Index unreviewed/created. No resident-facing report-list API. |

PostType: GeneralDiscussion=1, AskCommunity=2, RequestHelp=3, LostItem=4, FoundItem=5, Suggestion=6.

Status: Active=1, Resolved=2, Archived=3. ContactPreference: None=0, Call=1, WhatsApp=2, Both=3 (a separate enum; do not change Marketplace enum values).

Add database checks for enum ranges, trimmed nonempty content, field lengths, image slots/sizes and status/timestamp consistency. Resolved is valid only for AskCommunity, RequestHelp, LostItem and FoundItem. Active has no ResolvedAt/ArchivedAt; Resolved has ResolvedAt and no ArchivedAt; Archived has ArchivedAt and may retain prior ResolvedAt.

## Privacy and lifecycle

Creation publishes immediately. Only owners edit Active posts. Owners resolve eligible Active posts, reopen eligible Resolved posts and archive Active/Resolved posts. Reopening clears ResolvedAt. Archived is terminal through resident endpoints; no automatic expiry or permanent post deletion.

The feed includes Active and Resolved, with optional status/type filters. Archived posts, comments and images are unavailable to others, including through direct IDs. Owners retain historical read access. Resolved posts and photos remain readable to authenticated users.

Contact sharing defaults to None and needs an explicit selection with consent text. If enabled, detail responses expose only the permitted normalized contact action using the author's registered number; feeds/comments never contain phone numbers. Disabling sharing removes contact fields from subsequent responses. No block/flat details or public contact snapshots are added. Alternate numbers are outside this proposal.

Comments/replies can be created and edited only on Active posts. Authors may archive their own comments on visible Active/Resolved posts; post ownership grants no authority over another author's comment. Archived comment DTOs omit original content and display a removed-comment placeholder; existing replies remain intact. No new replies to an archived parent. No replies to replies. Comment count counts nonarchived comments and replies.

Top-level comments are paginated (default 20, maximum 50), oldest first with ID tie-breaker. Replies are fetched separately using parentCommentId and the same bounds, with replyCount/hasMore metadata. Do not eager-load all discussion threads.

Likes are permitted on visible Active/Resolved posts. PUT ensures a like exists; DELETE ensures it does not. Use PostgreSQL conflict-safe insertion and the unique constraint; repeated operations succeed without duplicate rows. Return likeCount and likedByMe, never a list of users.

Serialize lifecycle-dependent mutations with a post-specific transaction lock so a comment/image operation cannot race past resolution or archival. Check post/comment version tokens on edits, status changes, image mutations and comment archival; stale edits return 409. Do not change content UpdatedAt for likes, so the edited indicator reflects text edits.

## Duplicate submission protection

The browser generates one clientRequestId per post/comment submission and retains it while retrying uncertain requests. Store a canonical request hash and the key atomically with the entity. An identical retry returns the original ID/result; reusing a key with different content returns 409. Enforce uniqueness in PostgreSQL and test concurrent retries.

Create the post before photo uploads. Upload each selected image with a stable request ID, content fingerprint and current version, retaining pending previews on failure. An acknowledged retry must not create a second image or post; retry lookup occurs before stale-version rejection. The fingerprint can be stored with the image reference. A partially published post remains editable and the UI explicitly explains remaining uploads.

## API contracts

Base: /api/v1/community. Every endpoint requires a valid active session; mutations require X-KSC-Request: 1 and the existing restricted CORS policy.

| Method/path | Contract |
| --- | --- |
| GET /posts | q, filter (all/discussion/questions/help/lost-found/suggestions), optional postType/status, page, pageSize. Newest first, stable ID tie-breaker; items/total/page/pageSize. |
| GET /posts/mine | Owner-only history with type/status/search/pagination. |
| GET /posts/{id} | Visible details, own capabilities, display name/initials, status/timestamps/version, image URLs, comment/like counts and likedByMe. Contact actions only after explicit consent. |
| POST /posts | postType, title, description, contactPreference, clientRequestId. Owner/status derived server-side. 201 + Location; identical retries return existing result. |
| PUT /posts/{id} | Editable fields and concurrencyVersion; no owner/status assignment. |
| PATCH /posts/{id}/status | status and concurrencyVersion. |
| GET /posts/{id}/comments | Optional parentCommentId, page/pageSize; bounded roots or replies, never unbounded nested collections. |
| POST /posts/{id}/comments | content, optional parentCommentId, clientRequestId. |
| PUT /posts/{id}/comments/{commentId} | content and concurrencyVersion. Parent/post/author cannot change. |
| DELETE /posts/{id}/comments/{commentId} | Version via If-Match; logical archival. |
| PUT /posts/{id}/like | Idempotent like; updated count and likedByMe. |
| DELETE /posts/{id}/like | Idempotent unlike; updated count and likedByMe. |
| POST /posts/{id}/images | Multipart file, clientRequestId and concurrencyVersion; maximum three. |
| GET /posts/{id}/images/{imageId} | Authorized no-store JPEG; independently enforce Community visibility. |
| DELETE /posts/{id}/images/{imageId} | Version via If-Match; remove reference, shared cleanup handles orphan file. |
| PUT /posts/{id}/images/order | Complete imageIds and concurrencyVersion; choose cover/reorder. |
| POST /posts/{id}/reports | If approved: reason and optional description; private idempotent acknowledgement. |
| POST /posts/{id}/comments/{commentId}/reports | If approved: same report contract; validate comment/post pairing. |

Reject unknown/ownership JSON fields. Validation returns 400, missing session 401, invalid mutation header 403, inaccessible/nonowned content 404, version/transition conflict 409, body too large 413 and limits 429 with Retry-After. Server validates all enums, trimming, lengths and lifecycle rules.

Proposed configurable per-user fixed-window limits: posts 10/hour, comment writes 60/hour, like changes 120/hour, images 30/hour, reports 10/hour. Preserve the documented single-instance limitation. Validate request sizes and rate-limit failures too; do not log content, contact numbers, tokens or reporter details.

## Angular experience

Lazy routes: /community, /community/new, /community/mine, /community/:id, /community/:id/edit. Register new/mine before dynamic IDs. Add Community to Home; add My Posts to Profile without new bottom tabs.

Feed: + Create Post and My Posts with consistent styling, search, type/status controls, responsive cards with initials/name, relative time, description preview, optional cover, counts and Resolved badge.

Details: safe plain-text content, bounded gallery, publication/edited dates, explicit contact buttons only when opted in, Like/Unlike, paginated roots/replies and clear closed-discussion state for Resolved posts. Owner controls use confirmation dialogs. Preserve drafts on recoverable errors.

Create/edit: post-type dropdown, title/description with counters, optional images and opt-in contact sharing. Three-photo previews/remove/reorder, current HEIC guidance, disabled repeated submit, persisted retry IDs and partial-upload recovery.

My Posts: type/status filters, edit/resolve/reopen/archive controls, empty/loading/error/retry states. Report dialogs, if approved, show reason choices and optional explanation, with a private receipt and no author-visible reporter information.

## Reporting recommendation and operations

Include lightweight Report Post/Comment now. Community discussions introduce interpersonal abuse and privacy risks beyond item listings. Reporting offers a defined path to the owner without an admin dashboard or paid service.

Reasons: Harassment, Threats, Spam, Scam, IllegalContent, Privacy, InappropriateImage, Other. Reports do not automatically hide content or imply guaranteed response. Only visible nonarchived targets can be reported. Repeated reports by the same user return the same acknowledgement.

Extend the owner-operated procedure with a local maintenance command for bounded report review and post/comment takedown, using the owner's existing private database configuration (not a web admin endpoint). Record review outcome/time in the report, redact reporter identity from content authors and ordinary API responses, preserve evidence/history and verify resulting visibility. Owner review cadence and escalation availability must be settled before production rollout.

Guidelines prohibit harassment, threats, spam, scams, illegal content, publishing someone else's private information and inappropriate photos. No automated moderation or guaranteed-safety claims.

## Delivery and acceptance

| Phase | Work and evidence |
| --- | --- |
| 4.0 | After approval, fresh baseline builds/tests; preserve uncommitted Release 3; review migration/test setup and configuration without printing secrets. |
| 4.1 | Entities, mappings, forward Community migration; PostgreSQL 18 upgrade test with synthetic users/profiles/sessions/professions/vendors/recommendations/Marketplace listings and images. |
| 4.2 | Post APIs, validation, privacy, retry protection, filtering and lifecycle tests. |
| 4.3 | Bounded comments/replies, placeholders and idempotent likes; concurrency, nesting, author-only edits and resolution-race tests. |
| 4.4 | Shared cleanup first, then private Community images; test three-image limits, decoding/metadata, retry/count races and survival of referenced files in both modules. |
| 4.5 | Feed/details, cards, counts, safe rendering, contacts and pagination. |
| 4.6 | Create/edit forms, photo previews, validation and recovery from lost responses/failed uploads. |
| 4.7 | Comments/replies/likes UI and, if approved, report APIs/UI and maintenance workflow. |
| 4.8 | My Posts, resolve/reopen/archive, Home/Profile navigation and responsive checks. |
| 4.9 | Full existing/new backend and frontend suites, PostgreSQL 18 migration/security tests, isolated desktop/mobile browser journeys and documentation/handover. Back up local DB before local migration; no production migration. |

Build both applications and run relevant suites after significant phases; report changed files, migrations, actual results, unresolved failures and remaining work. Never count PostgreSQL-only assertions as verified by an InMemory run.

Security acceptance includes missing/revoked/inactive sessions; cross-author access; forged ownership; archived post/comment/image visibility; consent-based contacts; CSRF/preflight; no-store/no private SW caches; request/idempotency conflicts; concurrent likes; cross-module orphan retention; and private reports if approved.

Keep real SMS, HTTPS, physical iOS installed-PWA testing, credential rotation, backups and operational content removal as separate rollout prerequisites. No Release 5, admin panel, notices/events, chat, payments, push notifications or membership verification.

## Approval record

The owner approved starting Release 4 after committing and pushing Release 3. This included the recommended lightweight reporting mechanism and defaults: contact sharing off, registered-number-only opt-in, read-only Resolved discussions (authors may still archive their own comments), and likes allowed on Active/Resolved posts.

Release 3 was committed/pushed first as requested. Release 4 implementation followed approval; its commit/push and any public deployment require separate authorization.
