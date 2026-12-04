# Release 3 — Resident Marketplace

Implementation approved and completed in the working tree. Baseline: main at bfd0fbd. Handover updated 3 December 2026.

Source-control update, 4 December 2026: committed as f3896cc, authored by Abhay, and successfully pushed to origin/main before Release 4 began. The statements below about uncommitted work describe the original handover.

## Delivered and verified

- Phases 3.0–3.3: atomic PostgreSQL OTP consumption, offline-session retry, profession regression coverage; Marketplace entities, ten seeded categories, forward migration, authenticated APIs and private image storage.
- Phases 3.4–3.7: responsive browsing/details, conditional create/edit forms, previews/cover selection/reordering, My Listings lifecycle, Home/Profile integration.
- Phases 3.8–3.9: 27 backend tests passed on disposable PostgreSQL 18.7; 12 Angular tests passed. Both builds passed, with zero .NET warnings/errors. Desktop and mobile Chrome acceptance journeys passed. Documentation and emergency takedown procedure added.

Migration: 20261128195946_ResidentMarketplace. Adds MarketplaceCategories, MarketplaceListings and MarketplaceListingImages with foreign keys, checks, indexes, seeded categories and optimistic concurrency. A PostgreSQL upgrade test preserved synthetic existing users, professions and vendors. Existing migrations were not changed.

Local activation (3 December 2026): backed up the existing development database under the owner's LocalApplicationData/KirtisagarConnect/backups directory, then applied only the new forward migration. No database reset was performed.

Changed areas: Core Marketplace entities/contracts/storage interface; Infrastructure mappings/migration/listing/image/storage services; API Marketplace controller and cleanup worker; Angular Marketplace screens/services/tests, navigation and auth restoration; backend acceptance tests; README, changelog and architecture/database/API/security/release documentation.

Browser verification covered registration, listing creation with a photo, reserve/reactivate, type changes, offline-session retry, 390px layout without overflow, completion/archive, cross-resident and anonymous photo authorization, and logout. Screenshots are local test artifacts under .artifacts. This is not physical iOS installed-PWA verification.

Known rollout tasks: rotate previously exposed credentials, configure/verify real SMS, deploy HTTPS, verify installed iOS PWA behavior and maintain database/private-file backups. HEIC requires conversion to JPEG. Rate limits are per API instance; multiple instances require coordinated limits and shared private storage. No paid service, public deployment, commit or push was introduced.

## Approved design (historical planning detail)

The sections below record the approved design; the delivered implementation and verification above supersede their prospective wording.

## Phase 3.0 prerequisites

OtpService currently reads a challenge, increments attempts and saves consumption without concurrency protection. Serialize verification per challenge using a PostgreSQL row lock inside a short transaction. Persist failed-attempt increments before returning the error and commit consumption before returning success. Verify parallel correct requests yield exactly one success, parallel incorrect attempts cannot bypass the limit, and purpose/mobile binding and expiry remain enforced. Review registration uniqueness races and safe retry behavior after consumed challenges.

Angular initializeSession currently converts every failure to a null user. Introduce explicit checking, authenticated, unauthenticated and unavailable states. Only authentication rejection should require login. A network or server failure should show a retry view, preserve the destination and avoid granting access based on stale client state. Exercise guards, startup, reconnect, logout and expiry.

The service worker currently caches build assets with no API dataGroups. Keep private images outside public assets, exclude API paths from navigation fallback and prohibit caching authenticated API/image responses. Add no-store to auth responses as well.

Add profession regression tests for Business, Job and Other creation and switching in all directions, including clearing irrelevant fields, retained required contact data, ownership and existing records.

Current reviewed application configuration requires external database and OTP secrets. The original repository history exposed a database password default and OTP HMAC key, and local testing used supplied development credentials. The owner must rotate actual deployed/reused values. Never copy values into documentation. Development OTP logging requires both Development and an explicit flag. Production SMS, HTTPS hosting and installed iOS PWA testing remain rollout work.

## Entities and relationships

Use GUID keys and UTC DateTimeOffset timestamps. Marketplace ownership references the existing User identity. Read the permitted display name through ResidentProfile.

| Entity | Fields and constraints |
| --- | --- |
| MarketplaceCategory | Id, Name(80), DisplayOrder, IsActive. Unique name and order. Seed stable IDs for Furniture, Electronics, Home Appliances, Baby & Kids, Books & Education, Vehicles & Accessories, Sports & Fitness, Fashion & Accessories, Home & Kitchen, Other |
| MarketplaceListing | Id, OwnerResidentId FK, ListingType enum, CategoryId FK, Title(120), Description(3000), Price numeric(12,2) nullable, IsNegotiable, ItemCondition nullable enum, ExpectedExchangeItem(1000) nullable, ContactNumber(16), WhatsAppNumber(16) nullable, ContactPreference enum, Status enum, PublishedAt, ExpiresAt, CompletedAt nullable, CreatedAt, UpdatedAt, concurrency version |
| MarketplaceListingImage | Id, MarketplaceListingId FK, StorageKey(160) unique, ContentType(50), FileSize, DisplayOrder 0–4, CreatedAt. Unique listing/order pair |

ListingType values are ForSale, GiveAway, LookingToBuy and Exchange. Conditions are New, LikeNew, Good and Fair. ContactPreference values are Call, WhatsApp and Both. Status values are Active, Reserved, Completed, Expired and Archived.

ForSale requires positive price and condition. GiveAway stores zero price, requires condition and disables negotiability. LookingToBuy permits an optional positive budget and condition. Exchange requires condition and expected item, with an optional nonnegative additional amount. Negotiability applies only to ForSale. Clear irrelevant fields on type changes in both layers. Reject non-finite, excessive and over-precision amounts, invalid enums, inactive categories and invalid phone numbers. Store INR values consistently.

Add database checks for enum ranges, prices, conditional fields, expiry after publication and image ordering. Index owner/status/updated time and status/expiry/publication time, plus category/type/price for browse queries. Begin with parameterized PostgreSQL text matching and bounded pagination. Review actual query plans before adding more indexes.

## Lifecycle

Create immediately Active. Active may become Reserved, Completed or Archived. Reserved may return to Active or become Completed or Archived. Completed may be Archived. Expired may be renewed to Active or Archived. Archived is terminal through ordinary resident endpoints. Content edits are limited to effectively Active listings. Use a concurrency version to reject stale edits/status transitions with 409.

Compute effective Expired status for elapsed Active/Reserved entries on every read or mutation, regardless of cleanup timing. Public browsing includes unexpired Active and Reserved. Other statuses are visible only to the owner. Renewal updates publication and expiry to now plus the configured 30-day duration. Preserve original CreatedAt. Completion sets CompletedAt and displays Sold, Donated, Found or Exchanged by type. Retain historical records and avoid hard-delete endpoints.

## API contracts

All paths start with /api/v1/marketplace and require an active session.

| Method/path | Contract |
| --- | --- |
| GET /categories | Active seeded categories ordered for display |
| GET /listings | q, categoryId, listingType, condition, minPrice, maxPrice, sort=newest/priceAsc/priceDesc, page, pageSize; returns items, total, page, pageSize |
| GET /listings/{id} | Details, safe owner display name, permitted contact actions, image IDs and effective status |
| GET /listings/mine | Owner-only entries with optional effective status and pagination |
| POST /listings | Typed content payload; default contact to registered mobile; owner derived from session; 201 and Location |
| PUT /listings/{id} | Replace editable content with concurrency version; reject ownership fields |
| PATCH /listings/{id}/status | Target status and version; validate transition; return updated entry |
| POST /listings/{id}/renew | Version; renew effectively expired owner entry |
| POST /listings/{id}/images | Multipart image, serialized per listing; return image metadata |
| PUT /listings/{id}/images/order | Complete ordered image-ID list and version; transactional reorder |
| DELETE /listings/{id}/images/{imageId} | Remove owned image reference and schedule physical cleanup |
| GET /listings/{id}/images/{imageId} | Authorized private bytes, no-store, nosniff, fixed safe MIME |

Use 400 for validation, 401 for invalid sessions, 404 for unavailable records, 409 for stale/conflicting operations, 413 for oversized uploads, 415 for unsupported formats and 429 for limits. Cap page size at 50 with stable ID tie-breaking. Price sort excludes entries without amounts; the UI explains this behavior. Category/type/condition/price filters combine on the backend.

## Image storage and dependencies

Add IFileStorageService in Core with local implementation in Infrastructure. Configure an absolute storage root outside wwwroot and Angular public output. Generate opaque storage keys server-side and validate resolved paths remain under the root.

Accept at most five images and 5 MB input per image. Decode actual JPEG/PNG/WebP content, enforce dimension and decoded-pixel limits, reject corrupt files, re-encode and remove metadata including GPS. Reject HEIC with a clear conversion message initially. Select and verify a maintained image library and its license before adding the dependency; no paid component is authorized.

Preview and reorder selections in Angular before publishing. Create the listing first, then upload selected files with explicit partial-failure feedback and retry. Preserve selected previews until upload success, so an upload failure does not create duplicate listings.

Stage encoded files, lock the listing for count/order checks, then commit references. Remove files on failed transactions. Reconcile unreferenced files after a grace period and retry failed deletions through a background cleanup service. Never remove a referenced file during cleanup. Test interrupted uploads, concurrent uploads, reordering and crash recovery.

## Angular navigation

The actual app has Home and Profile navigation. It has no Explore page or Post menu.

Add a Marketplace Home card and My Listings link in Profile. Keep existing bottom navigation and directory links. Add lazy routes for /marketplace, /marketplace/new, /marketplace/mine, /marketplace/:id and /marketplace/:id/edit.

Build a browse screen with backend filters and responsive cards; a detail screen with gallery and conditional contacts; a shared conditional create/edit form with image previews; and My Listings with status filters and confirmation dialogs. Reuse existing Material buttons, typography and spacing. Display relative listing age and local dates, INR prices, Free/Budget/Exchange labels, Reserved and condition indicators. Default contacts from the current user and explain signed-in visibility. Use plain text rendering for descriptions.

## Security and rollout

Reuse the session validator through a shared protected-endpoint filter or authentication handler. Review origin/CSRF protection for all cookie mutations, including multipart uploads; SameSite and CORS alone are insufficient as a complete mutation policy. Apply per-resident create/upload limits and request body limits, with stricter anonymous limits at the host. Every image read must also authorize the listing.

Add concise guidelines against illegal items, scams, counterfeit goods and inappropriate content. Before rollout document an owner-operated emergency procedure that validates a reported ID, archives the entry through an authenticated maintenance command, records the reason and timestamp, and blocks photo access. Keep records for investigation. Exclude permanent deletion and an admin dashboard.

Unresolved security prerequisites are OTP atomicity, offline auth semantics, cookie mutation protection and selecting a safe image decoder. Resolve and verify them before the dependent implementation phases.

## Delivery and acceptance

3.0 — Stabilization, profession tests, configuration review, baseline builds and tests.

3.1 — Entities, seeded categories, constraints and forward migration; verify upgrade with synthetic Release 1/2 records on PostgreSQL 18.

3.2 — Authenticated listing APIs, validation, filters and ownership; test all four listing types and invalid payloads.

3.3 — Private storage and image processing; test content, size/count limits, ownership, metadata removal and cleanup.

3.4 — Browse/detail screens, cards, contacts and gallery; verify pagination, filtering and unavailable records.

3.5 — Conditional create/edit forms and image previews; verify field clearing, validation and partial upload recovery.

3.6 — My Listings and lifecycle; test every allowed/rejected transition, expiry without cleanup and concurrency conflicts.

3.7 — Home/Profile integration and mobile layouts; preserve Resident profession and Trusted Vendors.

3.8 — Full backend/frontend regression and security review, including revoked sessions, IDOR and image authorization; run actual tests against disposable PostgreSQL 18.

3.9 — Update README, AGENTS, progress, Release 2/3, architecture/database/API/security documentation and changelog; hand over results and remaining rollout tasks.

Each approved phase reports changed files, migrations, actual builds/tests, known issues and next steps. This planning pass ran no builds or tests and created no application migrations. Earlier Release 2 results are historical evidence only. Implementation, commits, pushes and public deployment await the applicable explicit owner authorization.
