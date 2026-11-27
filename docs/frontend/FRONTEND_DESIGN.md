# Kirtisagar Connect — Frontend Design

**Version:** 1.0
**Last Updated:** 2026-11-27
**Framework:** Angular (TypeScript)
**Type:** Progressive Web App (PWA)
**Design:** Mobile-first

---

## 1. Screen Flow

```mermaid
flowchart TD
    START["App Opens"] --> CHECK{"Valid Session?"}
    CHECK -->|Yes| DASH["Home Dashboard"]
    CHECK -->|No| LANDING["Landing / Login"]

    LANDING -->|"Register"| REG["Registration Screen"]
    LANDING -->|"Login"| LOGIN["Login Screen"]

    REG -->|"Send OTP"| OTP_REG["OTP Verification\n(purpose: Registration)"]
    LOGIN -->|"Send OTP"| OTP_LOGIN["OTP Verification\n(purpose: Login)"]

    OTP_REG -->|"OTP Verified"| DASH
    OTP_LOGIN -->|"OTP Verified"| DASH

    DASH -->|"Profile"| PROFILE["Profile Screen"]
    PROFILE -->|"Logout"| LANDING
```

## 2. Screens

### 2.1 Registration Screen (`/register`)

**Purpose:** New user registration.

**Layout:**
```
┌─────────────────────────────┐
│      Kirtisagar Connect     │
│         [Logo/Icon]         │
│                             │
│   ┌─────────────────────┐   │
│   │  Full Name          │   │
│   └─────────────────────┘   │
│                             │
│   ┌─────────────────────┐   │
│   │  Block Number       │   │
│   └─────────────────────┘   │
│                             │
│   ┌─────────────────────┐   │
│   │  Flat Number        │   │
│   └─────────────────────┘   │
│                             │
│   ┌─────────────────────┐   │
│   │  Mobile Number      │   │
│   └─────────────────────┘   │
│                             │
│   ┌─────────────────────┐   │
│   │     Send OTP        │   │
│   └─────────────────────┘   │
│                             │
│   Already have an account?  │
│          Login →            │
└─────────────────────────────┘
```

**Fields:**

| Field | Input Type | Placeholder | Validation |
|-------|-----------|-------------|------------|
| Full Name | text | Enter your full name | Required, 2–200 chars |
| Block Number | text | e.g., A, B1 | Required, 1–20 chars |
| Flat Number | text | e.g., 101 | Required, 1–20 chars |
| Mobile Number | tel | 10-digit mobile number | Required, valid Indian mobile |

**Behavior:**
- Mobile number input shows numeric keypad on mobile devices.
- Mobile number auto-prefixed with `+91` on submission.
- "Send OTP" disabled until all fields pass client-side validation.
- On "Send OTP" click:
  - Call `POST /api/v1/auth/send-otp` with `purpose: "Registration"`.
  - On success → navigate to OTP Verification with registration context.
  - On 409 (already exists) → show toast/message with link to Login.
  - On 429 (rate limit) → show cooldown message.
- "Login →" link navigates to `/login`.

### 2.2 Login Screen (`/login`)

**Purpose:** Returning user authentication.

**Layout:**
```
┌─────────────────────────────┐
│      Kirtisagar Connect     │
│         [Logo/Icon]         │
│                             │
│      Welcome Back!          │
│                             │
│   ┌─────────────────────┐   │
│   │  Mobile Number      │   │
│   └─────────────────────┘   │
│                             │
│   ┌─────────────────────┐   │
│   │     Send OTP        │   │
│   └─────────────────────┘   │
│                             │
│   Don't have an account?    │
│        Register →           │
└─────────────────────────────┘
```

**Behavior:**
- "Send OTP" disabled until mobile number is valid.
- On "Send OTP" click:
  - Call `POST /api/v1/auth/send-otp` with `purpose: "Login"`.
  - On success → navigate to OTP Verification with login context.
  - On 404 (not registered) → show toast/message with link to Register.
- "Register →" link navigates to `/register`.

### 2.3 OTP Verification Screen (`/verify-otp`)

**Purpose:** 6-digit OTP entry and verification. Shared by both registration and login flows.

**Layout:**
```
┌─────────────────────────────┐
│   ← Back                   │
│                             │
│      Verify Your Number     │
│                             │
│   OTP sent to +91****3210   │
│                             │
│   ┌──┬──┬──┬──┬──┬──┐      │
│   │  │  │  │  │  │  │      │
│   └──┴──┴──┴──┴──┴──┘      │
│                             │
│   ┌─────────────────────┐   │
│   │    Verify OTP       │   │
│   └─────────────────────┘   │
│                             │
│   Didn't receive OTP?       │
│   Resend OTP (in 30s)       │
└─────────────────────────────┘
```

**Behavior:**
- Shows masked mobile number (e.g., `+91****3210`).
- 6 individual digit inputs; auto-focus advances to next digit.
- Auto-submit when all 6 digits are entered.
- "Verify OTP" button also available.
- On verify:
  - **If Registration context:** Call `POST /api/v1/auth/register`.
  - **If Login context:** Call `POST /api/v1/auth/login`.
  - On success → update AuthContext, navigate to `/dashboard`.
  - On 401 (invalid OTP) → show inline error, clear inputs.
  - On 410 (expired) → show message, offer "Resend OTP".
  - On 429 (max attempts) → show message, offer "Resend OTP".
- "Resend OTP" with cooldown:
  - Initial cooldown: 30 seconds.
  - Subsequent: 60 seconds.
  - Calls `POST /api/v1/auth/send-otp` with same context.
- "← Back" returns to previous screen (Register or Login).

### 2.4 Home Dashboard (`/dashboard`)

**Purpose:** Main landing screen after authentication.

**Layout:**
```
┌─────────────────────────────┐
│  Kirtisagar Connect    [👤] │
├─────────────────────────────┤
│                             │
│  Welcome, Abhay Sharma!     │
│  Block A, Flat 101          │
│                             │
├─────────────────────────────┤
│                             │
│  ┌───────┐  ┌───────┐      │
│  │ 📢    │  │ 🔧    │      │
│  │Notices│  │Maint. │      │
│  └───────┘  └───────┘      │
│                             │
│  ┌───────┐  ┌───────┐      │
│  │ 👥    │  │ 🏠    │      │
│  │Visitor│  │Facility│     │
│  └───────┘  └───────┘      │
│                             │
│  (Future module tiles)      │
│                             │
├─────────────────────────────┤
│  🏠 Home  │  👤 Profile    │
└─────────────────────────────┘
```

**Behavior:**
- Displays authenticated user's Full Name, Block Number, and Flat Number.
- Module tiles are placeholders for future functionality; shown as "Coming Soon".
- Profile icon (top-right) or bottom nav navigates to Profile.
- Protected route: redirects to `/login` if session is invalid.

### 2.5 Profile Screen (`/profile`)

**Purpose:** Display resident details and provide logout.

**Layout:**
```
┌─────────────────────────────┐
│  ← Back          Profile    │
├─────────────────────────────┤
│                             │
│         [Avatar]            │
│                             │
│  Full Name                  │
│  Abhay Sharma               │
│                             │
│  Block Number               │
│  A                          │
│                             │
│  Flat Number                │
│  101                        │
│                             │
│  Mobile Number              │
│  +91 98765 43210            │
│                             │
├─────────────────────────────┤
│                             │
│   ┌─────────────────────┐   │
│   │      Logout         │   │
│   └─────────────────────┘   │
│                             │
└─────────────────────────────┘
```

**Behavior:**
- All fields are **read-only** in Release 1.
- Mobile number displayed but cannot be edited.
- "Logout" button:
  1. Shows confirmation dialog: "Are you sure you want to logout?"
  2. On confirm → calls `POST /api/v1/auth/logout`.
  3. Clears AuthContext.
  4. Navigates to `/login`.
- "← Back" returns to Dashboard.

## 3. Component Architecture

```mermaid
flowchart TD
    APP["AppComponent"] --> ROUTER["AppRoutes"]
    APP --> AUTH_SVC["AuthService (Singleton)"]

    ROUTER --> PUB["Public Routes"]
    ROUTER --> PROT["Protected Routes (AuthGuard)"]

    PUB --> REG["RegisterComponent"]
    PUB --> LOGIN["LoginComponent"]
    PUB --> OTP["OtpVerificationComponent"]

    PROT --> DASH["HomeDashboardComponent"]
    PROT --> PROF["ProfileComponent"]

    AUTH_SVC --> REG
    AUTH_SVC --> LOGIN
    AUTH_SVC --> OTP
    AUTH_SVC --> DASH
    AUTH_SVC --> PROF
```

### 3.1 Key Components & Services

| Item | File | Description |
|------|------|-------------|
| `AuthService` | `core/services/auth.service.ts` | Injectable singleton; manages auth state via `BehaviorSubject`; calls `/auth/me` on init |
| `AuthGuard` | `core/guards/auth.guard.ts` | `CanActivate` guard; redirects to `/login` if not authenticated |
| `NoAuthGuard` | `core/guards/no-auth.guard.ts` | Redirects authenticated users away from login/register to `/dashboard` |
| `AuthInterceptor` | `core/interceptors/auth.interceptor.ts` | `HttpInterceptor`; adds `withCredentials: true` to all requests |
| `RegisterComponent` | `features/auth/register/register.component.ts` | Registration form with 4 fields using Reactive Forms |
| `LoginComponent` | `features/auth/login/login.component.ts` | Login form with mobile number using Reactive Forms |
| `OtpVerificationComponent` | `features/auth/otp-verification/otp-verification.component.ts` | 6-digit OTP input + resend |
| `HomeDashboardComponent` | `features/dashboard/home-dashboard.component.ts` | Welcome screen with module tiles |
| `ProfileComponent` | `features/profile/profile.component.ts` | Profile display + logout |

### 3.2 API Client

`core/services/auth.service.ts` — Uses Angular `HttpClient` with `withCredentials: true` (set by `AuthInterceptor`).

```typescript
// Key methods
sendOtp(mobileNumber: string, purpose: 'Registration' | 'Login'): Observable<SendOtpResponse>
register(data: RegisterRequest): Observable<AuthResponse>
login(data: LoginRequest): Observable<AuthResponse>
getMe(): Observable<AuthResponse>
logout(): Observable<void>
```

## 4. PWA Configuration

### 4.1 Web App Manifest

Configured via `angular.json` and `ngsw-config.json`:

```json
{
  "name": "Kirtisagar Connect",
  "short_name": "KSConnect",
  "start_url": "/",
  "display": "standalone",
  "background_color": "#ffffff",
  "theme_color": "#1976d2",
  "icons": [...]
}
```

### 4.2 Service Worker Strategy

Uses `@angular/service-worker` (`ngsw-worker.js`):

- **App Shell:** `prefetch` asset group for HTML, CSS, JS bundles (install-time cache).
- **API Calls:** `freshness` data group for auth endpoints (network-first, no caching).
- **Offline:** Cached shell with "You are offline" message for API-dependent features.

## 5. Responsive Design

| Breakpoint | Target |
|------------|--------|
| < 480px | Mobile phones (primary) |
| 480–768px | Large phones / small tablets |
| 768–1024px | Tablets |
| > 1024px | Desktop (secondary) |

All screens are designed mobile-first. Forms use full-width inputs on mobile.

## 6. Accessibility

- All form inputs have associated `<label>` elements or `aria-label` attributes.
- Error messages linked via `aria-describedby`.
- Focus management: auto-focus first field on component init, return focus after errors.
- Color contrast ratio ≥ 4.5:1 for text.
- Touch targets ≥ 44×44px.
- Screen reader announcements for OTP send/verify results using Angular `LiveAnnouncer`.

## 7. Screens NOT in Release 1

> [!NOTE]
> These screens are deferred to future releases.

- **Pending Approval Screen** — "Your registration is under review"
- **Rejected Screen** — "Your registration was not approved"
- **Admin Dashboard** — Review and approve/reject registrations
- **Flat Selection Screen** — Pick from master flat list
- **Membership Type Selection** — Owner / Tenant / Family Member
- **Profile Edit Screen** — Edit occupation, company name, etc.
