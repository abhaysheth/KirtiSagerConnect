# Kirtisagar Connect

Build for the residents of approximately 288 flats in Kirtisagar Apartment, Ahmedabad. Abhay is the sole maintainer. Optimize for mobile use and a codebase one developer can operate.

## Architecture and coding conventions

Keep the Angular 22, TypeScript, Angular Material, SCSS and Angular PWA frontend. Use standalone feature components, typed API models, core services and guarded routes. Match existing navigation and accessible form behavior. The directory screens use Angular Material.

Keep the C# ASP.NET Core 10 LTS modular monolith, versioned REST API, EF Core 10, Npgsql and PostgreSQL 18. Keep HTTP contracts, validation and cookie handling in Api, entities, DTOs and interfaces in Core, and persistence and service implementations in Infrastructure. Follow the existing error envelope, cancellation-token flow, GUID identifiers and UTC timestamps. Keep changes small and preserve existing callers.

## Authentication and data

Registration requires full name, block, flat and a unique normalized mobile. Verify a purpose-bound OTP before activation or login. Returning residents use their originally registered number. Restore the persistent HttpOnly session through the API on startup and revoke it on logout. Validate the active session on every protected endpoint and derive ownership from the authenticated user. Enforce ownership on the server, including direct requests for another resident's records.

Use EF Core Code First and database constraints for invariants. Add forward migrations and review the generated SQL. Never edit applied migrations, drop or recreate the existing database, or run tests against resident data. Keep credentials, OTPs, tokens and resident details out of version control, logs, reports and service-worker caches. Use synthetic test fixtures and externally supplied secrets.

## Workflow and scope

Release 5 Notices, Events and Carpool implementation is approved; follow docs/RELEASE-5.md. This supersedes the older notices/events deferral below. Reuse existing roles for locally assigned NoticePublisher; registration never grants it. Check current capability on every official-content write. Preserve Release 1–4 and all existing maintenance commands. Extend image reconciliation to all modules before enabling new uploads. Release 4 is committed locally as de16687; do not push or commit Release 5 without explicit instruction.

Read docs/PROGRESS.md for actual verification and docs/RELEASE-2.md for approved directory behavior. Preserve registration, login, session restoration, logout, profile and dashboard. Obtain Abhay's approval before making major architectural changes, adopting paid services or deploying publicly.

After each significant phase build both applications, run relevant backend and frontend suites, and record commands, results, failures and unverified behavior in docs/PROGRESS.md. Exercise relational constraints against a disposable PostgreSQL 18 database and browser behavior against an isolated test API. Update docs/RELEASE-2.md when approved scope or contracts change.

Release 2 covers Resident profession and trusted vendor recommendations. Release 3 adds the private resident Marketplace. Approved Release 4 adds Community posts, bounded one-level replies, idempotent likes and private reports; see docs/RELEASE-4.md and docs/SECURITY.md. Keep contact sharing opt-in. Shared image cleanup must check references in both modules. Enforce session/owner checks, preserve history, and use forward migrations. Defer admin panels, approvals, membership verification, flat master validation, category management UI, notices/events, payments, private chat, ratings and advanced moderation. Do not commit, push or deploy without explicit approval.
