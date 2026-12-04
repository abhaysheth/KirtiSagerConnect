# Current status — 4 December 2026

Release 3 was committed and pushed to main as f3896cc (Abhay). Release 4 implementation is complete in the working tree: Community posts, comments/replies, likes, private photos, reports and owner maintenance. Contact sharing is opt-in. Release 4 has not been committed, pushed or publicly deployed.

Release 4 verification: 40 backend tests passed against disposable PostgreSQL 18.7, including concurrent post/comment/image retries and likes, cross-module file cleanup, private contacts and migration preservation of prior-module records. All 22 Angular tests passed. Angular production build passed; the maintenance tool build passed with zero warnings/errors. The two-user Chrome desktop/390px-mobile journey passed post/photo creation, comment/reply/removal, like, resolve/reopen, contact consent, report submission, maintenance takedown, archived photo access checks and My Posts.

Initial .NET restore was blocked by sandbox networking and succeeded with permitted network access. An isolated EF update initially used a stale pre-migration assembly; rebuilding resolved the pending-model warning. No existing database was reset. See RELEASE-4.md for the phase record and remaining rollout tasks.

Local activation: backed up the existing development database on 4 December 2026 and applied 20261204050027_ResidentCommunity successfully. Complete .NET solution build passed with zero warnings/errors. Release 4 code remains uncommitted.

## Release 3 handover (historical)

Release 2 implementation is complete at bfd0fbd, including Resident profession types, responsive cards, typography and local ProfessionTypes migration. Git was clean on main at the start of the Release 3 review.

Release 3 implementation is complete in the working tree. Approval was received for all implementation phases. Marketplace includes four listing types, private images, conditional forms, ownership, filters/pagination, lifecycle/expiry and Home/Profile navigation. Release 2.1 fixes OTP concurrency and offline session restoration.

Final verification: .NET build passed with zero warnings/errors; Angular production build passed; 27 backend tests passed on disposable PostgreSQL 18.7, including concurrent OTP consumption, concurrent photo uploads and migration preservation of existing synthetic resident/profession/vendor rows. Twelve Angular tests passed. The default InMemory run passed 26 tests before the PostgreSQL-only migration test was added; PostgreSQL-only assertions require the relational test environment.

A real Chrome desktop/390px-mobile journey passed registration, publishing with a photo, reserve/reactivate, listing-type edit, offline-session retry, completion/archive, private-image authorization and logout. Screenshots were inspected. API and image responses are no-store; generated service-worker configuration includes static assets only and excludes API navigation fallback. Physical iOS installation and live SMS delivery remain unverified.

On 3 December 2026, a private pg_dump backup was created before applying ResidentMarketplace to the local development database. The forward migration completed successfully without resetting existing data.

The local database password and historical OTP key must be rotated wherever actually used. Values are intentionally omitted. No commit, push or public deployment was performed. See RELEASE-3.md and SECURITY.md for handover and rollout prerequisites. The sections below are historical evidence.

# Release 2 implementation — 27 November 2026

**Completed.** Added authenticated resident business and vendor directories, owner-only listing changes, private personal views, explicit shared-number confirmation, independent recommendations and aggregate counts. Angular Material is installed. The additive EF migration was exercised on a disposable PostgreSQL 18.7 instance. The development proxy now targets the API launch profile.

**Release 1 repairs.** Removed tracked database and OTP key defaults and the console SMS sender. The browser cookie now receives the expiry returned by the validated server session on restoration and directory access. An optional Android/SIM gateway accepts OTP delivery requests. No paid provider was enrolled. Real handset delivery needs an owner's configured device and SIM.

**Verification.** .NET Release and Angular production builds succeeded. All 11 backend tests passed both with the default fixture and with PostgreSQL 18.7. Four Angular tests passed. The backend HTTP tests cover ownership, forged fields, session renewal, deactivation, independent vendor recommendations, shared numbers and concurrent recommendation creation on PostgreSQL. A Chrome mobile-viewport journey registered a synthetic resident through the real API and a simulated gateway, created/edited/deactivated a business, recommended a vendor, reopened an authenticated page and logged out.

**Pending rollout.** Supply private database, OTP and optional gateway settings, rotate formerly published credentials where applicable, and review the migration before applying it to resident data. Physical PWA installation and live SIM delivery remain unverified. The earlier OTP concurrency and offline restoration observations remain open. No deployment or production migration was performed.

## Original handover status · 27 November 2026

Baseline reviewed on clean main at `634efbd` (first commit, also origin/main). Completed the source, configuration, documentation and test review. This section records the original handover. Current release results appear above.

## Repository map

| Location | Responsibility |
| --- | --- |
| KirtiSagerConnect.slnx | API, Core, Infrastructure and xUnit projects targeting net10.0 |
| src/KirtiSagerConnect.Api | AuthController, error middleware, dependency registration, cookie and CORS settings |
| src/KirtiSagerConnect.Core | Entities, contracts, auth DTOs, errors and phone normalization |
| src/KirtiSagerConnect.Infrastructure | Auth, SMS, OTP and session services, Npgsql context, entity mappings, design-time factory and migrations |
| src/kirtisager-connect-web | Standalone Angular routes, auth/profile/dashboard features, RxJS user state, SCSS, manifest, icons and production service worker |
| tests/KirtiSagerConnect.Tests | HTTP acceptance tests using a fake SMS sender, controllable time and EF InMemory |
| docs | PRD, implementation plan and architecture, database, API and frontend designs. The frontend also has a CLI README. No repository-specific Gemini or Antigravity instructions were found. |

The frontend declares Angular/CLI ^22.3.0 and TypeScript ~6.0.2. Material is absent from package.json. Infrastructure references EF Core and the Npgsql EF provider at 10.0.*. Floating patch versions make subsequent restores less reproducible.

## Release 1 verification

| Capability | Evidence and limit |
| --- | --- |
| Four-field registration and unique mobile | Register form and API collect all four fields. AuthService normalizes the phone and creates User and ResidentProfile after verification. The migration enforces mobile uniqueness. Sequential duplicate rejection passed. Concurrent PostgreSQL registration remains untested. |
| OTP and original-number login | A challenge binds purpose and normalized number. HMAC verification, five-minute expiry, three attempts and a send limit are implemented. Acceptance tests cover valid, wrong and expired challenges and unregistered login. Actual mobile delivery is missing. |
| Persistent session and reopening | A random 32-byte token goes into a persistent HttpOnly, SameSite=Lax cookie, Secure outside development. The database stores its hash. Startup waits for GET /api/v1/auth/me and populates the route guards' user state. HTTP cookie authentication passed. Installed-PWA reopening was not exercised. |
| Logout | Confirming logout posts to the API, which revokes the session and clears the cookie. Backend logout/login coverage passed. |
| Profile and home | Guarded routes display name, block and flat. Profile also displays the read-only registered mobile. Dashboard service tiles are placeholders. Source and production build verified. Screen interactions lack automated coverage. |

One InitialCreate migration (20261127062146) defines Users, ResidentProfiles (one per user), OtpChallenges, AuthenticationSessions, Roles and UserRoles (unique user/role pair). A user may hold multiple sessions. Application and design-time configuration target PostgreSQL through Npgsql. Live server version, applied migrations and production delivery were not verified. No existing database data was accessed for the tests.

## Build and test record

| Command | Result |
| --- | --- |
| dotnet build KirtiSagerConnect.slnx | Debug output locked by an already-running API process |
| dotnet build KirtiSagerConnect.slnx -c Release --no-restore | Passed with zero warnings and errors using SDK 10.0.404 |
| dotnet test KirtiSagerConnect.slnx -c Release --no-build | 7 passed, including six auth acceptance tests and one empty scaffold test |
| npm run build (web project) | Production bundle passed, 340.96 kB initial raw size |
| npm test -- --watch=false (web project) | 2 passed, app creation and router outlet only |

## Known issues and pending verification

1. **Production OTP delivery and secrets.** Program.cs always registers ConsoleSmsService, which logs sensitive authentication data. App settings, startup and design-time code contain credential or key defaults. Before resident use, remove sensitive logging, externalize settings, assess any published values for rotation, and approve an SMS delivery option.
2. **Session lifetime and network errors.** SessionService extends the server expiry within 15 days of expiry, but /me does not refresh the original 30-day cookie. Angular treats a network failure during restoration as logged out. Test expiration, renewal and offline reopen separately.
3. **Concurrent requests.** OTP attempt counting and consumption use read/modify/save. Registration checks for duplicates before insertion. Verify atomic single-use and attempt limits and map unique-index conflicts to a stable client response with disposable PostgreSQL tests.
4. **Local startup.** npm start calls ng serve without configuring the supplied proxy. Its target port is 5000 while the default API HTTP profile uses 5107. Align the two before a browser acceptance run.
5. **Coverage.** EF InMemory cannot establish production uniqueness or transaction behavior. Run the migration chain and auth concurrency tests on disposable PostgreSQL 18, then register, login, install, close, reopen, visit profile/dashboard and log out against an isolated HTTPS test environment. Keep auth and directory API responses out of offline caches.

**Next action at handover:** Abhay reviews the Release 2 proposal and decides the shared-number conflict policy and category lists. Track production SMS and Release 1 verification separately from directory implementation.
