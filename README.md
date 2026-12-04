# Kirtisagar Connect

Private community application built with Angular 22, Angular Material, ASP.NET Core 10, EF Core 10 and PostgreSQL (deployment target: 18).

Release 1 provides OTP registration, login, persistent sessions, Home and Profile. Release 2 adds **Resident profession** (Business, Job, Other) and Trusted Vendors. Release 3 adds the private resident Marketplace and authentication stabilization. Release 4 adds Community discussions, questions, help requests, lost/found posts and suggestions.

Release 5 adds **Society Notices, Society Events and Carpool**, with dashboard summaries and Profile shortcuts. Notices require a locally assigned NoticePublisher role; registration never grants it. Events distinguish resident and official organizers, support private-by-default contacts, and enforce Going capacity atomically. Carpool supports one-time and recurring schedules in Asia/Kolkata, explicit contact sharing and owner-managed history. No push notifications, payments or bookings are included.

Open Home → Society Notices / Society Events / Carpool. Notice publishers also see Manage Notices and Manage Official Events. Profile includes My Events, Events I'm Attending and My Rides. See [Release 5 handover](docs/RELEASE-5.md) and [local permission/report commands](docs/SECURITY.md).

## Community

Open Home → Community, or Profile → My Posts. Posts publish immediately; only the author edits or archives them. Questions, help requests and lost/found posts can be resolved and reopened. Resolved discussions remain readable but do not accept new comments or edits. Comments support one level of replies and author-only removal; removed parents retain their replies.

Like/Unlike is idempotent. Contacts are private by default; an explicit Call/WhatsApp choice shares the registered mobile on the post's detail screen. Up to three optional photographs use the same private storage and image processing as Marketplace. Cleanup checks both modules before removing unreferenced files.

Report Post/Comment creates a private report for the sole owner, without automatic content removal or an admin dashboard. The local maintenance command and review procedure are documented in [SECURITY.md](docs/SECURITY.md). See [Release 4 handover](docs/RELEASE-4.md) for contracts and verification.

## Local development

Install .NET 10 SDK, Node/npm compatible with Angular 22, and PostgreSQL. Restore packages with `dotnet restore` and `npm ci` in `src/kirtisager-connect-web`.

Supply private API settings through environment variables or .NET user secrets:

- `ConnectionStrings__DefaultConnection`: PostgreSQL connection string.
- `Security__OtpHmacSecret`: a random secret of at least 32 characters.
- `Sms__UseDevelopmentSender=true`: **Development only**, explicitly enables console OTPs for local testing.
- For real SMS, configure `Sms__Endpoint`, `Sms__Username`, `Sms__Password` for the optional Android/SIM gateway instead. No paid service is required by the implementation.
- Optional `Marketplace__StorageRoot`: an absolute private directory outside web roots. Defaults to the operating-system user's LocalApplicationData/KirtisagarConnect/private-marketplace.
- Optional `Marketplace__ExpiryDays`: 1–365; default 30.
- Optional `Carpool__ExpiryDays`: 1–365; default 30 for recurring rides. One-time rides expire at departure.

Back up an existing database before applying forward migrations. Export the connection environment variable for the EF design-time factory, then run:

```powershell
dotnet tool restore --tool-manifest dotnet-tools.json
dotnet ef database update --project src/KirtiSagerConnect.Infrastructure --startup-project src/KirtiSagerConnect.Api
dotnet run --project src/KirtiSagerConnect.Api --launch-profile http
```

In a separate terminal:

```powershell
cd src/kirtisager-connect-web
npm.cmd start -- --host 0.0.0.0
```

Open http://localhost:4200. The development proxy forwards /api to port 5107. On an iPhone connected to the same trusted Wi-Fi, use the computer's LAN address and port 4200. This does not establish production HTTPS or installed-PWA readiness.

## Marketplace

Home → Resident Marketplace. Publish Sell an Item, Give Away, Looking to Buy or Exchange listings immediately. Categories, search, conditions, price filters, sorting and pagination are handled by the API. My Listings is available from Marketplace and Profile.

Owners can edit Active/Reserved entries, reserve/reactivate, mark Sold/Donated/Found/Exchanged, archive and renew expired entries. Photos are optional: five maximum, JPEG/PNG/WebP, up to 5 MB each. HEIC requires conversion. Photos are decoded, orientation-corrected, resized and re-encoded without source metadata. Every image request checks the active session and listing visibility.

## Verification

```powershell
dotnet build KirtiSagerConnect.slnx -c Release --artifacts-path .artifacts/release5
dotnet test KirtiSagerConnect.slnx -c Release --artifacts-path .artifacts/release5
cd src/kirtisager-connect-web
npm.cmd run build
npm.cmd test -- --watch=false
```

For relational acceptance tests, set `KSC_TEST_PG_PORT` and `KSC_TEST_PG_PASSWORD` for an isolated PostgreSQL 18 instance on 127.0.0.1, with a `ksc_test` login allowed to create databases. Each factory creates a unique synthetic database. **Never point tests at resident data.** The default InMemory run does not execute PostgreSQL-only concurrency and migration assertions.

See [release handover](docs/RELEASE-3.md), [verification record](docs/PROGRESS.md), [API contracts](docs/api/API_DESIGN.md) and [security/operations](docs/SECURITY.md). Production SMS, HTTPS deployment, credential rotation and physical iOS PWA installation are separate rollout tasks.
