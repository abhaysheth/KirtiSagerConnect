# Kirtisagar Connect — Implementation Plan

**Version:** 1.0
**Last Updated:** 2026-11-27
**Release:** 1 — Simplified Registration & Login

---

## 1. Release 1 Scope Summary

Release 1 delivers the foundational authentication system:

| Feature | Status |
|---------|--------|
| Registration (4 fields + OTP) | ✅ In Scope |
| Login (Mobile + OTP) | ✅ In Scope |
| Persistent Session (HttpOnly Cookies) | ✅ In Scope |
| Session Check on App Open | ✅ In Scope |
| Logout | ✅ In Scope |
| Home Dashboard (name, block, flat) | ✅ In Scope |
| Profile Screen (read-only + logout) | ✅ In Scope |
| Membership Type Selection | ❌ Deferred |
| Flat Validation Against Master | ❌ Deferred |
| Pending/Approval Workflow | ❌ Deferred |
| Admin Approval Dashboard | ❌ Deferred |
| Occupation / Company Fields | ❌ Deferred |

## 2. Implementation Phases

### Phase 1: Project Setup & Infrastructure

**Duration:** 1–2 days

| # | Task | Details |
|---|------|---------|
| 1.1 | Create .NET solution | `KirtiSagerConnect.sln` with 3 projects: Api, Core, Infrastructure |
| 1.2 | Create Angular app | `ng new` with TypeScript, standalone components, Angular Service Worker for PWA |
| 1.3 | Configure PostgreSQL | Local development database setup |
| 1.4 | Set up EF Core | DbContext, connection string, initial configuration |
| 1.5 | Configure CORS | Allow frontend origin |
| 1.6 | Add project dependencies | NuGet packages (EF Core, Npgsql, etc.) and npm packages (Angular Material, etc.) |
| 1.7 | Set up development tooling | .editorconfig, .gitignore, linting |

### Phase 2: Domain Model & Database

**Duration:** 1–2 days

| # | Task | Details |
|---|------|---------|
| 2.1 | Create entity classes | User, ResidentProfile, OtpChallenge, AuthenticationSession, Role, UserRole |
| 2.2 | Create EF configurations | Fluent API configurations for all entities (indexes, constraints, relationships) |
| 2.3 | Create initial migration | `InitialCreate` migration |
| 2.4 | Create seed data | `SeedRoles` migration for Resident, SocietyAdmin roles |
| 2.5 | Verify migration | Apply migration, verify schema in database |

### Phase 3: Core Services — OTP

**Duration:** 1–2 days

| # | Task | Details |
|---|------|---------|
| 3.1 | Implement `IOtpService` | Generate, hash, verify OTP |
| 3.2 | Implement `ISmsService` | Interface + stub/console implementation for development |
| 3.3 | Implement OTP send logic | Create OtpChallenge, rate limiting, validation |
| 3.4 | Implement OTP verify logic | Hash comparison, attempt tracking, expiry check, consumption |
| 3.5 | Add E.164 normalization | Phone number parsing and normalization utility |
| 3.6 | Write unit tests | OTP generation, hashing, verification, expiry |

### Phase 4: Core Services — Auth & Sessions

**Duration:** 2–3 days

| # | Task | Details |
|---|------|---------|
| 4.1 | Implement `ISessionService` | Create, validate, revoke, refresh sessions |
| 4.2 | Implement `IAuthService` | Register, login, get profile, logout orchestration |
| 4.3 | Implement cookie management | Set/clear Secure HttpOnly cookies |
| 4.4 | Implement session middleware | Extract and validate session on each request |
| 4.5 | Write unit tests | Registration, login, session validation, logout |

### Phase 5: API Controllers

**Duration:** 1–2 days

| # | Task | Details |
|---|------|---------|
| 5.1 | Create `AuthController` | All 5 endpoints |
| 5.2 | Create request DTOs | SendOtpRequest, RegisterRequest, LoginRequest |
| 5.3 | Create response DTOs | AuthResponse, ErrorResponse |
| 5.4 | Add request validation | FluentValidation or Data Annotations |
| 5.5 | Add error handling middleware | Global exception handler with consistent error responses |
| 5.6 | Write integration tests | Full endpoint testing against test database |

### Phase 6: Frontend — Auth Screens

**Duration:** 2–3 days

| # | Task | Details |
|---|------|---------|
| 6.1 | Set up routing | Angular Router with route guards (`AuthGuard`, `NoAuthGuard`) |
| 6.2 | Create AuthService | Singleton service with `BehaviorSubject` for auth state; `/auth/me` check via `APP_INITIALIZER` |
| 6.3 | Create HTTP interceptor | `AuthInterceptor` to set `withCredentials: true` on all requests |
| 6.4 | Build Registration Component | 4-field Reactive Form, validation, Send OTP |
| 6.5 | Build Login Component | Mobile input Reactive Form, Send OTP, Register link |
| 6.6 | Build OTP Verification Component | 6-digit input, verify, resend with cooldown |
| 6.7 | Mobile-first styling | Responsive, accessible forms with Angular Material or SCSS |

### Phase 7: Frontend — Dashboard & Profile

**Duration:** 1–2 days

| # | Task | Details |
|---|------|---------|
| 7.1 | Build Home Dashboard | Welcome message, block/flat display, module tiles |
| 7.2 | Build Profile Screen | Read-only profile details, logout button with confirmation |
| 7.3 | Bottom navigation | Home / Profile tabs |

### Phase 8: PWA Setup

**Duration:** 1 day

| # | Task | Details |
|---|------|---------|
| 8.1 | Configure Web App Manifest | Name, icons, theme, display mode via `angular.json` |
| 8.2 | Set up Angular Service Worker | `@angular/service-worker` with `ngsw-config.json` for app shell caching |
| 8.3 | Test installability | Verify PWA install prompt, standalone mode |
| 8.4 | Test session persistence | Close/reopen PWA, verify session survives |

### Phase 9: Integration & Testing

**Duration:** 2–3 days

| # | Task | Details |
|---|------|---------|
| 9.1 | End-to-end flow testing | Complete registration → dashboard → logout → login flow |
| 9.2 | Acceptance test execution | All 16 acceptance criteria from PRD |
| 9.3 | Security review | Cookie config, OTP security, rate limiting, no plaintext storage |
| 9.4 | PWA session testing | Test across browser close, PWA close, device restart |
| 9.5 | Error scenario testing | Invalid OTP, expired OTP, duplicate mobile, unregistered login |
| 9.6 | Mobile device testing | Test on actual mobile devices / emulators |
| 9.7 | Bug fixes | Address issues found during testing |

## 3. Total Estimated Duration

| Phase | Duration |
|-------|----------|
| Phase 1: Project Setup | 1–2 days |
| Phase 2: Domain Model & Database | 1–2 days |
| Phase 3: OTP Services | 1–2 days |
| Phase 4: Auth & Sessions | 2–3 days |
| Phase 5: API Controllers | 1–2 days |
| Phase 6: Frontend Auth | 2–3 days |
| Phase 7: Frontend Dashboard | 1–2 days |
| Phase 8: PWA Setup | 1 day |
| Phase 9: Integration & Testing | 2–3 days |
| **Total** | **12–20 days** |

## 4. Dependencies

| Dependency | Required For | Notes |
|------------|-------------|-------|
| PostgreSQL | Phase 2+ | Local development instance |
| SMS Gateway | Phase 3 | Use console/stub for dev; real provider for staging/prod |
| HTTPS Certificate | Phase 8 | Required for Secure cookies and PWA; use dev cert locally |

## 5. What Is NOT Being Built

> [!CAUTION]
> The following items from earlier requirement discussions are explicitly excluded from Release 1 implementation. They remain documented as Future Enhancements in the PRD.

- ❌ Membership type selection (Owner/Tenant/Family Member)
- ❌ Occupation and Company/Business Name fields
- ❌ Flat master table and flat validation
- ❌ Pending registration status
- ❌ SocietyAdmin approval/rejection workflow
- ❌ Admin dashboard for managing registrations
- ❌ Pending approval, waiting for admin, or rejected screens
- ❌ Multiple residents per flat management
- ❌ Membership history tracking

The database schema and API architecture are designed to accommodate these features when they are authorized for development.

## 6. Acceptance Test Matrix

Each test maps to a PRD acceptance criterion:

| # | Test | Phase | Method |
|---|------|-------|--------|
| 1 | New user registers with 4 fields | 9.2 | E2E |
| 2 | OTP sent to mobile | 9.2 | E2E + SMS log |
| 3 | Invalid OTP rejected | 9.5 | Integration |
| 4 | Expired OTP rejected | 9.5 | Integration |
| 5 | Verified OTP → account + profile created | 9.2 | E2E + DB check |
| 6 | Post-registration → Dashboard | 9.2 | E2E |
| 7 | Duplicate mobile rejected | 9.5 | Integration |
| 8 | Existing user login works | 9.2 | E2E |
| 9 | Unregistered mobile login → no account | 9.5 | Integration |
| 10 | Returning user → no OTP needed | 9.4 | E2E (PWA) |
| 11 | Close/reopen PWA → session valid | 9.4 | E2E (PWA) |
| 12 | Logout → session revoked | 9.2 | E2E + DB check |
| 13 | Login after logout → OTP required | 9.2 | E2E |
| 14 | Profile unchanged after logout/login | 9.2 | E2E + DB check |
| 15 | Mobile number read-only in profile | 9.2 | E2E |
| 16 | Security: cookies, OTP hashing | 9.3 | Security review |
