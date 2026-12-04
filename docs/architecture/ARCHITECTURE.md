# Kirtisagar Connect — Architecture Document

**Version:** 1.0

## Release 5 implementation update

Notices, Events and Carpool remain modules in the existing monolith. Core defines typed entities/DTOs. Infrastructure owns NoticeService, EventService, CarpoolService, current-role PublisherPermissionService, ActivityLocks, ActivityImageService and ActivityReportService. API controllers own session/CSRF/rate checks and versioned REST contracts. New routes share the scoped ProblemDetails handling; older API contracts stay compatible.

NoticePublisher reuses Roles/UserRoles and is assigned only through the owner maintenance console, with transactional audit. Official writes lock the permission identity before their target; revocation uses the same permission lock. Events serialize RSVP and lifecycle/capacity changes per event. Dates are UTC instants except carpool's explicit local DateOnly/TimeOnly and Asia/Kolkata weekday schedule. Shared image reconciliation protects Marketplace, Community, Notices and Events.

Angular lazy activity routes share typed API models and responsive Material form/list/detail components with module-specific fields. Home adds a lightweight summary endpoint, notices/events/carpool cards, unread count and upcoming event; Profile adds personal contributions. Existing static-only PWA caching/offline session retry are preserved. No external service, Admin Panel, push delivery, booking or payment architecture is introduced. See ../RELEASE-5.md for verified scope and limits.

## Release 4 implementation update

Community is a module in the existing monolith: Core entities/DTOs, Infrastructure services/mappings and Api controllers/middleware. CommunityService owns posts, comments, reactions and reports; CommunityImageService applies Community-specific authorization while reusing IFileStorageService/LocalFileStorageService. PrivateImageCleanup checks both modules' references. CommunityMaintenance is a local console tool, not an administrative web API.

Angular adds lazy feed/detail/My Posts and create/edit routes, a reusable comment view and CommunityService. Home/Profile retain the existing navigation. New Community errors use scoped ProblemDetails, preserving older error contracts. Session validation, cookies, mutation headers and image processing reuse the established infrastructure.

## Release 3 implementation update

The modular monolith now includes Marketplace. Core owns entities, DTOs and IFileStorageService. Infrastructure owns MarketplaceService, MarketplaceImageService, LocalFileStorageService and EF mappings. Api owns session/cookie enforcement, MarketplaceController, per-resident request limits and the hourly cleanup worker. Angular lazy-loads browse/detail/My Listings and create/edit components.

Image bytes live outside the web root; PostgreSQL stores references only. Listing mutations use version tokens; image mutations additionally use per-listing PostgreSQL advisory locks. OTP verification uses a separate per-challenge transaction lock. API responses are no-store and are excluded from service-worker data caching. See ../SECURITY.md and ../RELEASE-3.md for current operational contracts. Diagrams below describe the original Release 1 architecture.
**Last Updated:** 2026-11-27

---

## 1. System Architecture Overview

```mermaid
flowchart TB
    subgraph Client["Client (PWA)"]
        A["Angular SPA (TypeScript)"]
        SW["Service Worker"]
    end

    subgraph Server["Backend (ASP.NET Core)"]
        API["Web API Controllers"]
        SVC["Application Services"]
        REPO["Repositories"]
        MW["Middleware"]
    end

    subgraph External["External Services"]
        SMS["SMS Gateway"]
    end

    subgraph Data["Data Store"]
        DB["PostgreSQL"]
    end

    A <-->|HTTPS + HttpOnly Cookie| API
    SW -->|Cache Shell| A
    API --> MW
    MW --> SVC
    SVC --> REPO
    SVC --> SMS
    REPO --> DB
```

## 2. Solution Structure

```
KirtiSagerConnect/
├── docs/                              # Project documentation
│   ├── PRD.md
│   ├── architecture/
│   │   └── ARCHITECTURE.md
│   ├── api/
│   │   └── API_DESIGN.md
│   ├── database/
│   │   └── DATABASE_DESIGN.md
│   └── frontend/
│       └── FRONTEND_DESIGN.md
│
├── src/
│   ├── KirtiSagerConnect.Api/         # ASP.NET Core Web API project
│   │   ├── Controllers/
│   │   │   └── AuthController.cs
│   │   ├── Program.cs
│   │   ├── appsettings.json
│   │   └── KirtiSagerConnect.Api.csproj
│   │
│   ├── KirtiSagerConnect.Core/        # Domain models, interfaces
│   │   ├── Entities/
│   │   │   ├── User.cs
│   │   │   ├── ResidentProfile.cs
│   │   │   ├── OtpChallenge.cs
│   │   │   ├── AuthenticationSession.cs
│   │   │   ├── Role.cs
│   │   │   └── UserRole.cs
│   │   ├── Interfaces/
│   │   │   ├── IAuthService.cs
│   │   │   ├── IOtpService.cs
│   │   │   ├── ISmsService.cs
│   │   │   └── ISessionService.cs
│   │   ├── DTOs/
│   │   │   ├── SendOtpRequest.cs
│   │   │   ├── RegisterRequest.cs
│   │   │   ├── LoginRequest.cs
│   │   │   └── AuthResponse.cs
│   │   └── KirtiSagerConnect.Core.csproj
│   │
│   ├── KirtiSagerConnect.Infrastructure/  # EF Core, SMS, services
│   │   ├── Data/
│   │   │   ├── AppDbContext.cs
│   │   │   ├── Configurations/
│   │   │   │   ├── UserConfiguration.cs
│   │   │   │   ├── ResidentProfileConfiguration.cs
│   │   │   │   ├── OtpChallengeConfiguration.cs
│   │   │   │   ├── AuthSessionConfiguration.cs
│   │   │   │   ├── RoleConfiguration.cs
│   │   │   │   └── UserRoleConfiguration.cs
│   │   │   └── Migrations/
│   │   ├── Services/
│   │   │   ├── AuthService.cs
│   │   │   ├── OtpService.cs
│   │   │   ├── SessionService.cs
│   │   │   └── SmsService.cs
│   │   └── KirtiSagerConnect.Infrastructure.csproj
│   │
│   └── kirtisager-connect-web/        # Angular PWA frontend
│       ├── src/
│       │   ├── app/
│       │   │   ├── app.component.ts
│       │   │   ├── app.config.ts
│       │   │   ├── app.routes.ts
│       │   │   ├── core/
│       │   │   │   ├── services/
│       │   │   │   │   └── auth.service.ts
│       │   │   │   ├── guards/
│       │   │   │   │   └── auth.guard.ts
│       │   │   │   ├── interceptors/
│       │   │   │   │   └── auth.interceptor.ts
│       │   │   │   └── models/
│       │   │   │       └── auth.models.ts
│       │   │   ├── features/
│       │   │   │   ├── auth/
│       │   │   │   │   ├── register/
│       │   │   │   │   │   └── register.component.ts
│       │   │   │   │   ├── login/
│       │   │   │   │   │   └── login.component.ts
│       │   │   │   │   └── otp-verification/
│       │   │   │   │       └── otp-verification.component.ts
│       │   │   │   ├── dashboard/
│       │   │   │   │   └── home-dashboard.component.ts
│       │   │   │   └── profile/
│       │   │   │       └── profile.component.ts
│       │   │   └── shared/
│       │   │       └── components/
│       │   ├── environments/
│       │   │   ├── environment.ts
│       │   │   └── environment.prod.ts
│       │   ├── index.html
│       │   ├── main.ts
│       │   └── styles.scss
│       ├── angular.json
│       ├── ngsw-config.json
│       ├── package.json
│       └── tsconfig.json
│
├── tests/
│   ├── KirtiSagerConnect.Api.Tests/
│   └── KirtiSagerConnect.Infrastructure.Tests/
│
└── KirtiSagerConnect.sln
```

## 3. Backend Architecture

### 3.1 Layered Architecture

| Layer | Project | Responsibility |
|-------|---------|---------------|
| **API** | `KirtiSagerConnect.Api` | HTTP controllers, middleware, request validation, cookie management |
| **Core** | `KirtiSagerConnect.Core` | Domain entities, DTOs, service interfaces (no dependencies on infrastructure) |
| **Infrastructure** | `KirtiSagerConnect.Infrastructure` | EF Core DbContext, migrations, service implementations (OTP, SMS, session) |

### 3.2 Authentication Flow

```mermaid
sequenceDiagram
    participant U as User (PWA)
    participant API as Backend API
    participant DB as PostgreSQL
    participant SMS as SMS Gateway

    Note over U, SMS: Registration Flow
    U->>API: POST /auth/send-otp {mobile, purpose: "Registration"}
    API->>DB: Check mobile not exists
    API->>DB: Create OtpChallenge (hashed OTP)
    API->>SMS: Send OTP
    API->>U: 200 {otpChallengeId}

    U->>API: POST /auth/register {name, block, flat, mobile, challengeId, otp}
    API->>DB: Verify OTP challenge
    API->>DB: Create User + ResidentProfile + Session (transaction)
    API->>U: 201 + Set-Cookie: ksc_session

    Note over U, SMS: Session Check (App Reopen)
    U->>API: GET /auth/me (cookie attached)
    API->>DB: Validate session
    API->>U: 200 {user profile}

    Note over U, SMS: Login Flow (After Logout)
    U->>API: POST /auth/send-otp {mobile, purpose: "Login"}
    API->>DB: Check mobile exists + active
    API->>DB: Create OtpChallenge
    API->>SMS: Send OTP
    API->>U: 200 {otpChallengeId}

    U->>API: POST /auth/login {mobile, challengeId, otp}
    API->>DB: Verify OTP + Lookup User
    API->>DB: Create Session
    API->>U: 200 + Set-Cookie: ksc_session

    Note over U, SMS: Logout
    U->>API: POST /auth/logout (cookie attached)
    API->>DB: Revoke session
    API->>U: 200 + Clear-Cookie
```

### 3.3 Session Management Strategy

| Aspect | Implementation |
|--------|---------------|
| Token Type | Cryptographically random refresh token |
| Token Storage (Server) | SHA-256 hash in `AuthenticationSessions` |
| Token Delivery | Secure, HttpOnly, SameSite=Lax cookie |
| Session Duration | 30 days (configurable) |
| Session Renewal | Sliding window; extend on activity |
| Revocation | Set `RevokedAt`; immediate effect |
| Multiple Sessions | Allowed (different devices) |
| Client Storage | Cookie only; no localStorage tokens |

## 4. Frontend Architecture

### 4.1 PWA Configuration

- **Installable:** Web App Manifest with icons, name, theme
- **Offline Shell:** Angular Service Worker (`@angular/service-worker`) caches the app shell
- **Session Persistence:** HttpOnly cookie survives PWA close/reopen
- **Startup Check:** `AuthService` calls `GET /auth/me` via `APP_INITIALIZER` on bootstrap

### 4.2 Route Protection

```
/ (root)
├── /register          → RegisterComponent (public)
├── /login             → LoginComponent (public)
├── /verify-otp        → OtpVerificationComponent (public, transient)
├── /dashboard         → HomeDashboardComponent (protected via AuthGuard)
└── /profile           → ProfileComponent (protected via AuthGuard)
```

Protected routes use an Angular `CanActivate` guard (`AuthGuard`) that redirects to `/login` if no valid session.
Public auth routes use a `NoAuthGuard` that redirects to `/dashboard` if session is valid.

### 4.3 State Management

- **AuthService** (injectable singleton): Manages authentication state via RxJS `BehaviorSubject` (user profile, loading, authenticated flag).
- On app bootstrap (`APP_INITIALIZER`): calls `/auth/me`.
  - Success → set user, router navigates to dashboard.
  - 401 → clear state, show login.
- On register/login success → set user, router navigates to dashboard.
- On logout → clear state, router navigates to login.
- **AuthInterceptor** (`HttpInterceptor`): Ensures `withCredentials: true` on all API requests so cookies are sent.

## 5. Security Architecture

| Concern | Mitigation |
|---------|-----------|
| OTP brute force | Max 3 attempts per challenge; rate limiting |
| OTP interception | 5-minute expiry; one-time use |
| Session hijacking | HttpOnly, Secure, SameSite cookies |
| XSS token theft | No tokens in localStorage; HttpOnly prevents JS access |
| CSRF | SameSite=Lax cookie policy |
| Credential storage | OTP hashed (HMAC-SHA256); refresh tokens hashed (SHA-256) |
| Session revocation | Server-side session table with `RevokedAt` |
| Account enumeration | Consistent response timing; generic error messages on sensitive endpoints |

## 6. Technology Decisions

| Decision | Choice | Rationale |
|----------|--------|-----------|
| Backend Framework | ASP.NET Core (.NET 8+) | Performance, C# ecosystem, strong typing |
| Frontend Framework | Angular (TypeScript) | Full-featured framework, built-in PWA support, RxJS, DI, strong typing |
| Database | PostgreSQL | Open source, robust, UUID support |
| ORM | EF Core (Code First) | Type-safe migrations, LINQ queries |
| Session Mechanism | Custom cookie-based | Full control over session lifecycle |
| SMS Provider | Pluggable interface | ISmsService abstraction allows swapping providers |
| PWA | @angular/service-worker | Built-in Angular Service Worker for offline shell caching, installability |

## 7. Future Architecture Extensions

> [!NOTE]
> Planned for future releases; architecture designed to accommodate these.

- **Admin Panel:** Role-based access for SocietyAdmin
- **Flat Master Data:** Validation service against master list
- **Membership Workflow:** State machine for Pending → Approved/Rejected
- **Push Notifications:** Firebase Cloud Messaging integration
- **File Uploads:** Profile photos, documents
- **Real-time:** SignalR for live updates
