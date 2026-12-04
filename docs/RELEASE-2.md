# Release 2 · directories

Directory access is for signed-in residents. Publication is immediate after a valid submission. See PROGRESS.md for the Release 1 baseline.

## Final implementation status — 28 November 2026

Completed and committed as bfd0fbd on main. The resident directory is named Resident profession and supports Business, Job and Other. Business entries include optional address and description. Job entries include title, company, profession and contact. ProfessionTypes is a forward migration applied locally. The owner confirmed the interface on laptop and iPhone. Mobile Safari review does not establish installed-PWA verification.

The development OTP sender is explicitly enabled only in Development for local manual testing. Real SMS delivery, production HTTPS and physical PWA installation remain rollout tasks. Release 2.1 stabilization is implemented with Release 3: transactional PostgreSQL OTP consumption, a retry state for unavailable session restoration, API no-store/service-worker exclusions, and Business/Job/Other transition regression tests. See RELEASE-3.md for verification.

## Data model

| Entity | Fields and invariants |
| --- | --- |
| BusinessListing | GUID, owner User FK, name, fixed category code, description, normalized contact mobile, active flag, created/updated UTC. Index owner and active/category. A resident can own multiple listings. |
| Vendor | GUID, display name, normalized name, category code, normalized mobile, created UTC. Index mobile for candidate lookup. A contact number alone never establishes identity. |
| VendorRecommendation | GUID, vendor FK, recommending User FK, optional short note, created UTC. Unique (vendor, user) makes retries safe and preserves one recommendation per resident per vendor. |

Use fixed, versioned category codes with display labels. Use business categories of food, retail, professional services, home services and other. Use vendor categories of plumbing, electrical, cleaning, appliance repair and other. A listing supplies its own contact number. Do not automatically publish the resident's registration number, block or flat.

## Authenticated REST contracts

All paths below are relative to /api/v1. Resolve the resident from the validated session on the server. Use bounded page sizes, a stable order and typed validation errors.

| Method and path | Behavior |
| --- | --- |
| GET /businesses?q=&category=&page= | Search active listings by name or description and apply category filter |
| GET /businesses/{id} | Active details and contact actions. Inactive details visible only to owner |
| GET /me/businesses | All listings owned by the current resident, including inactive |
| POST /businesses | Validate fields, derive owner, create active listing, return 201 |
| PATCH /businesses/{id} | Owner-only field updates or deactivation. Reject owner reassignment |
| GET /vendors?q=&category=&page= | Search/filter recommended providers with recommendation counts |
| GET /vendors/{id} | Provider identity, contact and recommendation count |
| POST /vendor-recommendations | Submit provider identity, mobile, category and optional note. Return created or already-recommended result |
| GET /me/vendor-recommendations | Current resident's individual records and associated providers |

**Shared-number workflow.** Normalize the number using the existing phone utility. On a match, return candidate IDs, names and categories for confirmation. A resident can select a matching provider or flag a distinct provider. Verify the selected ID, normalized mobile and identity fields again on submission. Never silently attach by phone. The approved policy for different providers sharing a number is explicit separate creation after confirmation. Ambiguous identical names and categories need another distinguishing detail or a conflict response. Preserve existing recommendations and provider identity. Serialize lookup and creation for the same normalized number within a database transaction and enforce a unique identity key for confirmed equivalents. Test two simultaneous first submissions, duplicate retries and multiple residents recommending the same provider.

## Angular experience

Add guarded dashboard links to Businesses and Trusted Vendors. Each directory has a search field, category selector, paginated results, empty/loading/error states and a detail screen. Details offer accessible Call and WhatsApp links built from the validated contact number. Provide My Businesses with active/inactive status, a shared create/edit form and a deactivation confirmation. Provide Recommend Vendor with candidate comparison and explicit confirmation, and My Vendor Recommendations with links to details. Reuse typed API services, Material controls and the existing mobile shell. Avoid rendering another resident's private profile or caching authenticated responses.

## Delivery sequence and acceptance

1. Agree category codes, shared-number handling and recommendation visibility. Document request/response examples and field limits using synthetic data.
2. Add reusable server-side session authentication for directory routes using the existing token validator. Verify missing, expired, revoked and inactive-user sessions return 401. Cover cross-resident writes and forged ownership fields. Review cookie-based mutation requests for CSRF protection.
3. Add entity mappings and a forward migration. Inspect SQL and apply the migration to a disposable PostgreSQL 18 instance containing synthetic Release 1 fixtures. Verify existing users and sessions still work and new foreign keys and uniqueness rules hold.
4. Deliver the business endpoints and UI as one vertical slice. Test immediate visibility, search/filter combinations, owner updates and deactivation. Confirm inactive records disappear from directory searches and direct links for other residents.
5. Deliver vendor identity lookup, transactional recommendation writes and UI. Test alternate phone formats, shared contacts, confirmation mismatches, concurrent submissions, independent recommendations and private personal views.
6. Run both builds and existing suites after each slice. Add HTTP/relational integration tests, Angular component tests and mobile-browser journeys with two synthetic residents. Verify keyboard navigation, accessible labels, narrow screens, call/WhatsApp targets, PWA reopening and logout. Record results in PROGRESS.md.

## Configuration and rollout

Abhay approved both directories, separate confirmed providers sharing a number, fixed category lists and public aggregate counts within the resident directory. Individual notes are visible in the recommending resident's own view.

Supply the API's database connection via ConnectionStrings__DefaultConnection and a random OTP signing secret via Security__OtpHmacSecret (at least 32 bytes). Inject both into the API process using local private configuration or deployment secrets. The EF design-time factory reads ConnectionStrings__DefaultConnection from the environment. Rotate any real values previously used from the published configuration. Changing the OTP key invalidates outstanding challenges.

The ResidentDirectories migration adds Businesses, Vendors and VendorRecommendations. Review the migration against a backup of the intended database before rollout. For local development, run the API's HTTP launch profile and npm start in the web project. The development proxy forwards /api requests to port 5107.

### Optional OTP delivery from an Android phone

An Android phone with SMS service can act as the sender through SMS Gateway for Android's local server. Its SIM and mobile plan determine delivery availability, limits and charges. This option requires the phone to stay connected while residents sign in. The API sends the submitted number and short-lived code only to the configured endpoint.

1. Enable Local Server in the gateway app on your own device and start the service. For local development, use a USB-connected, authorized device and Android platform tools. With the app on its default port, run `adb forward tcp:18080 tcp:8080` on the API host.
2. Set Sms__Endpoint to `http://127.0.0.1:18080/message` and supply Sms__Username and Sms__Password from the device through private server configuration. Remote endpoints require trusted HTTPS. Keep gateway credentials out of Angular, Git and chat.
3. Restart the API and request a code on a number you control. A successful request means the gateway accepted the message. Verify handset arrival separately. With missing configuration or gateway failure, the API returns SMS_UNAVAILABLE. Automated tests use a simulated sender.

[Gateway local server documentation](https://docs.sms-gate.app/getting-started/local-server/)
