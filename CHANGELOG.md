# Changelog

## Release 5 — 5 December 2026 (uncommitted)

- Audited local NoticePublisher grants/revocations, current-request authorization and official-content audit records.
- Society Notices with priority/pinning, expiry, private images, read tracking and unread counts.
- Resident/official Events with private contacts, optional cover, RSVP, atomic capacity, cancellation and owner history.
- Carpool offers/requests with one-time or weekday schedules, explicit contact consent, expiry and recurring renewal.
- Responsive Material forms, lists/details, Home summaries, navigation and Profile contribution shortcuts.
- Private activity reports and maintenance takedown; shared cleanup preserves all four modules' images.
- Three forward migrations; PostgreSQL 18 upgrade/acceptance coverage. 53 backend and 35 frontend tests passed; builds and desktop/mobile browser journey passed.
- Local development database backed up and migrated. Release 4 committed locally as de16687; no Release 5 commit/push or public deployment.

## Release 4 — 4 December 2026 (committed locally as de16687)

- Six Community post types, private feed/details, create/edit forms and My Posts.
- Owner-only resolution/reopening/archival, explicit contact consent and bounded comments/replies.
- Idempotent likes, post/comment retries and image retries with database uniqueness.
- Three-photo uploads using existing private processing; cleanup preserves references in both modules.
- Private post/comment reports and a local owner-operated review/takedown command.
- Forward ResidentCommunity migration, PostgreSQL 18 upgrade/concurrency tests and desktop/mobile acceptance.
- Release 3 committed as f3896cc and pushed to main with the owner's authorization.

## Release 3 — 3 December 2026 (committed 4 December as f3896cc)

- Private resident Marketplace: Sell an Item, Give Away, Looking to Buy and Exchange.
- Ten seeded database categories, conditional validation, owner-managed lifecycle, configurable expiry and renewal.
- Server-side search, filters, sorting, pagination and responsive browse/detail/create/edit/My Listings screens.
- Private photo uploads, previews, cover selection, ordering, metadata stripping, authorization and orphan cleanup.
- Home/Profile navigation, contact visibility guidance and community rules.
- Atomic PostgreSQL OTP consumption, offline-session retry state and explicit API caching protections.
- Forward ResidentMarketplace migration; preserves existing resident and directory tables.
- Backend/frontend acceptance coverage and PostgreSQL 18/browser verification.

## Release 2 — 28 November 2026

- Resident profession: Business, Job and Other; conditional forms, consistent typography and responsive cards.
- Trusted Vendors and explicit duplicate-provider confirmation.
- Optional Android/SIM SMS adapter and explicit Development-only OTP sender.
- Committed baseline: bfd0fbd.
