# Kirtisagar Connect — Database Design

**Version:** 1.0

## Release 5 schema update

Three additive migrations: 20261204132057_NoticePublisherPermission, 20261204132529_SocietyNotices, 20261204135558_SocietyEventsCarpoolAndImages. They seed an unassigned NoticePublisher role and add PermissionChangeAudits, SocietyNotices, SocietyNoticeReads, NoticeChangeAudits, SocietyEvents, SocietyEventParticipations, EventChangeAudits, CarpoolListings, ActivityImages and ResidentActivityReports. No prior migration or existing resident data is replaced.

All content has GUID identifiers/versions and restrictive User FKs. Create request keys are unique per author and paired with payload hashes. Notice reads are unique per notice/user; participation per event/user. Enum/text/date/capacity/seat/schedule/return-time checks enforce structural invariants. Events persist a ScheduleLocked flag once any Going occurs; PostgreSQL target locks enforce aggregate capacity. Notices use ArchivedAt plus optional expiry; Events use Published/Cancelled/Archived; Carpool uses Active/Closed/Expired/Archived with effective expiry evaluated from UTC ExpiresAt.

Carpool stores local departure DateOnly (one-time), TimeOnly, optional same-day return, weekday mask (Sunday bit 0) and fixed Asia/Kolkata timezone. One-time expiry is its local departure converted to UTC; recurring defaults to 30 days and can be renewed only after expiry. Indexes support owner/request uniqueness, lifecycle/date browsing and participant/read lookups.

ActivityImages has exactly one NoticeId/EventId FK. Unique target/order permits slots 0–2 for notices and only slot 0 for events; private key and request hash support safe storage/retries. Reports have exactly one EventId/CarpoolListingId FK and filtered unique reporter/target indexes. Permission/content audit rows preserve actors/actions/timestamps; permission audits also retain reasons and no-op outcomes. APIs do not expose audit/report/participant identities.

The PostgreSQL 18.7 upgrade acceptance test preserved synthetic users, profiles, sessions, professions, vendors/recommendations, Marketplace and all Community content/references. Local PostgreSQL 19 development migration was applied only after private backup and stopping the old cleanup worker; deployment target remains 18.

## Release 4 schema update

Forward migration 20261204050027_ResidentCommunity adds posts, comments, image references, reactions and private reports. Posts reference User; comments reference the post, User and an optional same-post parent via composite foreign key. Services enforce one-level replies. Images have unique post/order slots 0–2. Reactions are unique per post/user. Reports have exactly one post/comment target and filtered unique reporter/target indexes.

Posts/comments use GUID concurrency tokens. Creation request keys plus hashes are unique per author; image request keys are unique per post. Checks constrain enums, trimmed content, lengths and status/timestamps. Status is Active=1, Resolved=2, Archived=3; no automatic expiry. Resolved is restricted to question/help/lost/found types. UTC timestamps and restrictive foreign keys preserve history. The PostgreSQL 18 upgrade test preserved all existing module records and Marketplace image references.

## Release 3 schema update

Forward migration 20261128195946_ResidentMarketplace adds MarketplaceCategories (ten seeded active categories), MarketplaceListings (User owner and category foreign keys) and MarketplaceListingImages (private storage references).

Prices use numeric(12,2), timestamps use timestamp with time zone, and Version is a GUID concurrency token. Status/expiry/publication, category/type/price and owner/status indexes support browsing. Enum, price/type and image-order check constraints enforce invariants. Unique listing/order slots 0–4 bound image count. Foreign keys restrict destructive deletion.

Status values: Active=1, Reserved=2, Completed=3, Expired=4, Archived=5. Active/Reserved records with ExpiresAt at or before current UTC time are treated as Expired in reads, even without a cleanup job. Ordinary endpoints never permanently delete listings. PostgreSQL 18.7 upgrade and constraint tests passed with synthetic prior-release records preserved. Existing applied migrations remain unchanged.
**Last Updated:** 2026-11-27
**ORM:** Entity Framework Core (Code First)
**Database:** PostgreSQL

---

## 1. Entity-Relationship Diagram

```mermaid
erDiagram
    Users ||--o| ResidentProfiles : "has one"
    Users ||--o{ AuthenticationSessions : "has many"
    Users ||--o{ UserRoles : "has many"
    Roles ||--o{ UserRoles : "has many"

    Users {
        uuid Id PK
        string MobileNumber UK "E.164 format"
        bool IsMobileVerified
        bool IsActive
        datetime CreatedAt
        datetime UpdatedAt
    }

    ResidentProfiles {
        uuid Id PK
        uuid UserId FK,UK "unique"
        string FullName
        string BlockNumber
        string FlatNumber
        datetime CreatedAt
        datetime UpdatedAt
    }

    OtpChallenges {
        uuid Id PK
        string MobileNumber "E.164 format"
        string OtpHash "hashed OTP"
        string Purpose "Registration or Login"
        datetime ExpiresAt
        int Attempts
        bool IsConsumed
        datetime CreatedAt
    }

    AuthenticationSessions {
        uuid Id PK
        uuid UserId FK
        string RefreshTokenHash "hashed token"
        datetime CreatedAt
        datetime ExpiresAt
        datetime LastUsedAt
        datetime RevokedAt "nullable"
        string DeviceInfo "nullable"
    }

    Roles {
        uuid Id PK
        string Name UK
        string Description
    }

    UserRoles {
        uuid Id PK
        uuid UserId FK
        uuid RoleId FK
        datetime AssignedAt
    }
```

## 2. Table Details

### 2.1 Users

The core identity record. One row per registered mobile number.

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| Id | UUID | PK, default: `gen_random_uuid()` | |
| MobileNumber | VARCHAR(20) | NOT NULL, UNIQUE | Stored in E.164 format (e.g., `+919876543210`) |
| IsMobileVerified | BOOLEAN | NOT NULL, default: `false` | Set to `true` after OTP verification |
| IsActive | BOOLEAN | NOT NULL, default: `true` | Supports future account suspension |
| CreatedAt | TIMESTAMPTZ | NOT NULL, default: `now()` | |
| UpdatedAt | TIMESTAMPTZ | NOT NULL, default: `now()` | Updated on any modification |

**Indexes:**
- `IX_Users_MobileNumber` — Unique index on `MobileNumber`

### 2.2 ResidentProfiles

Profile information linked 1:1 with a User.

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| Id | UUID | PK, default: `gen_random_uuid()` | |
| UserId | UUID | NOT NULL, UNIQUE, FK → Users(Id) | One profile per user |
| FullName | VARCHAR(200) | NOT NULL | |
| BlockNumber | VARCHAR(20) | NOT NULL | Free-text; not validated against master in R1 |
| FlatNumber | VARCHAR(20) | NOT NULL | Free-text; not validated against master in R1 |
| CreatedAt | TIMESTAMPTZ | NOT NULL, default: `now()` | |
| UpdatedAt | TIMESTAMPTZ | NOT NULL, default: `now()` | |

**Indexes:**
- `IX_ResidentProfiles_UserId` — Unique index on `UserId`

### 2.3 OtpChallenges

Tracks OTP challenges for both registration and login.

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| Id | UUID | PK, default: `gen_random_uuid()` | Returned to client as `OtpChallengeId` |
| MobileNumber | VARCHAR(20) | NOT NULL | E.164 format |
| OtpHash | VARCHAR(255) | NOT NULL | HMAC-SHA256 or bcrypt hash of OTP |
| Purpose | VARCHAR(20) | NOT NULL | `Registration` or `Login` |
| ExpiresAt | TIMESTAMPTZ | NOT NULL | Typically `CreatedAt + 5 minutes` |
| Attempts | INT | NOT NULL, default: `0` | Incremented on each verification attempt |
| IsConsumed | BOOLEAN | NOT NULL, default: `false` | Set to `true` after successful verification |
| CreatedAt | TIMESTAMPTZ | NOT NULL, default: `now()` | |

**Indexes:**
- `IX_OtpChallenges_MobileNumber_Purpose` — Composite index on `(MobileNumber, Purpose)` for lookup
- `IX_OtpChallenges_ExpiresAt` — For cleanup of expired challenges

**Security rules:**
- Maximum 3 verification attempts per challenge; after that, challenge is invalidated.
- OTP expires after 5 minutes.
- Once consumed (`IsConsumed = true`), cannot be reused.
- Plaintext OTP is **never** stored.

### 2.4 AuthenticationSessions

Server-side session records for persistent login.

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| Id | UUID | PK, default: `gen_random_uuid()` | |
| UserId | UUID | NOT NULL, FK → Users(Id) | |
| RefreshTokenHash | VARCHAR(255) | NOT NULL | SHA-256 hash of the refresh token |
| CreatedAt | TIMESTAMPTZ | NOT NULL, default: `now()` | |
| ExpiresAt | TIMESTAMPTZ | NOT NULL | e.g., 30 days from creation |
| LastUsedAt | TIMESTAMPTZ | NOT NULL | Updated on each session refresh |
| RevokedAt | TIMESTAMPTZ | NULL | Set when session is revoked (logout) |
| DeviceInfo | VARCHAR(500) | NULL | User-Agent or device fingerprint |

**Indexes:**
- `IX_AuthSessions_UserId` — Non-unique index on `UserId`
- `IX_AuthSessions_RefreshTokenHash` — Unique index for token lookup

**Session lifecycle:**
- Created on successful registration or login.
- Refresh token sent as Secure, HttpOnly cookie.
- `LastUsedAt` updated on each `/auth/me` or token refresh call.
- `RevokedAt` set on logout; revoked sessions are permanently invalidated.
- Expired sessions (`ExpiresAt < now()`) are treated as invalid.

### 2.5 Roles (Future-ready)

Pre-seeded roles for RBAC. Retained for future modules but not enforced in registration flow.

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| Id | UUID | PK | |
| Name | VARCHAR(50) | NOT NULL, UNIQUE | e.g., `Resident`, `SocietyAdmin` |
| Description | VARCHAR(200) | NULL | |

**Seed data:**

| Name | Description |
|------|-------------|
| Resident | Standard resident user |
| SocietyAdmin | Society administration privileges |

### 2.6 UserRoles

Many-to-many relationship between Users and Roles.

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| Id | UUID | PK | |
| UserId | UUID | NOT NULL, FK → Users(Id) | |
| RoleId | UUID | NOT NULL, FK → Roles(Id) | |
| AssignedAt | TIMESTAMPTZ | NOT NULL, default: `now()` | |

**Indexes:**
- `IX_UserRoles_UserId_RoleId` — Unique composite index (prevent duplicate assignments)

**Release 1 behavior:** Every new user is automatically assigned the `Resident` role. No admin approval step.

## 3. EF Core Migration Strategy

- Use **Code First** migrations as the authoritative schema mechanism.
- Initial migration: `InitialCreate` — creates all tables, indexes, and constraints.
- Seed migration: `SeedRoles` — inserts `Resident` and `SocietyAdmin` roles.
- All schema changes go through `dotnet ef migrations add <Name>`.
- `DbContext.OnModelCreating()` defines all relationships, indexes, and constraints.

## 4. Future Schema Extensions (Not in Release 1)

> [!NOTE]
> These tables/columns are designed for but NOT created in Release 1.

- **Flats** master table — `Id`, `BlockNumber`, `FlatNumber`, `IsActive`
- **ResidentProfiles.MembershipType** — `Owner`, `Tenant`, `FamilyMember`
- **ResidentProfiles.MembershipStatus** — `Pending`, `Approved`, `Rejected`, `Suspended`
- **ResidentProfiles.Occupation** — optional text field
- **ResidentProfiles.CompanyName** — optional text field
- **ResidentProfiles.FlatId** — FK → Flats(Id), replacing free-text block/flat
- **MembershipHistory** table — tracking membership changes over time
