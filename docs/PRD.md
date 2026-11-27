# Kirtisagar Connect — Product Requirements Document (PRD)

**Version:** 1.0
**Last Updated:** 2026-11-27
**Status:** Active — Release 1 Scope

---

## 1. Overview

Kirtisagar Connect is a Progressive Web Application (PWA) for the residents of Kirtisagar housing society. It provides a digital platform for community interaction, services, and management.

## 2. Release 1 — Core Scope

Release 1 focuses exclusively on **simplified resident registration, OTP-based authentication, persistent sessions, and the foundational home dashboard**.

### 2.1 Registration

A new user registers with exactly four mandatory fields:

| # | Field | Constraints |
|---|-------|-------------|
| 1 | Full Name | Required, non-empty |
| 2 | Block Number | Required, non-empty |
| 3 | Flat Number | Required, non-empty |
| 4 | Mobile Number | Required, unique, E.164 format |

**Explicitly excluded from Release 1:**
- Membership Type (Owner / Tenant / Family Member)
- Occupation
- Company / Business Name
- Flat validation against a master table
- Pending membership status
- SocietyAdmin approval workflow

### 2.2 Registration Flow

```
User opens app → Register
  → Fills: Full Name, Block, Flat, Mobile
  → Clicks "Send OTP"
  → Receives 6-digit OTP on mobile
  → Enters OTP
  → Backend verifies OTP
  → Account + Resident Profile created (immediately active)
  → User auto-authenticated → Home Dashboard
```

**Rules:**
- Mobile number must be unique across all accounts.
- Mobile numbers stored in E.164 format.
- OTP must be verified before account creation.
- Duplicate mobile → show "Account already exists" with link to Login.
- No admin approval; account is active immediately upon OTP verification.

### 2.3 Login Flow (Returning User)

```
User opens app → Login
  → Enters registered mobile number
  → Clicks "Send OTP"
  → Receives 6-digit OTP
  → Enters OTP
  → Backend verifies: mobile exists, OTP valid, account active
  → Authenticated → Home Dashboard
```

**Rules:**
- Login uses the mobile number from registration.
- Login does not create a new profile.
- Login does not allow changing the registered mobile number.
- Unregistered mobile → show "No account found" with link to Register.

### 2.4 Persistent Login Session

Once authenticated (via registration or login), the user remains logged in across:
- Browser close / reopen
- PWA close / reopen
- Device restart

**Implementation:**
- Secure, HttpOnly cookies for session management.
- Secure session renewal / refresh mechanism.
- On app open: check session via `GET /api/v1/auth/me`.
  - Valid session → Home Dashboard.
  - Invalid/expired → Login screen.
- No long-lived credentials in `localStorage`.
- Backend-driven session revocation support.

### 2.5 Logout

Available from Profile section:
1. Show confirmation dialog.
2. Revoke server-side session.
3. Clear authentication cookies / client-side session state.
4. Redirect to Login.
5. Next access requires fresh OTP login.

Logout **does not** delete the user's account, profile, posts, listings, or any other data.

### 2.6 Home Dashboard

After authentication, displays:
- User's Full Name
- Block Number and Flat Number
- Access to application modules (future modules will appear here)

### 2.7 Profile Screen

Displays resident details:
- Full Name
- Block Number
- Flat Number
- Mobile Number (read-only)
- Logout button

## 3. Acceptance Criteria — Release 1

| # | Scenario | Expected Result |
|---|----------|-----------------|
| 1 | New user registers with name, block, flat, mobile | Account created |
| 2 | OTP sent to entered mobile | OTP received |
| 3 | Invalid OTP submitted | Rejected with error |
| 4 | Expired OTP submitted | Rejected with error |
| 5 | Valid OTP → account + profile created | Immediate active account |
| 6 | After registration → Home Dashboard | Auto-redirect |
| 7 | Duplicate mobile registration | Rejected, directed to Login |
| 8 | Existing user logs in with registered mobile | Authenticated |
| 9 | Login with unregistered mobile | No account created, shown Register link |
| 10 | Returning user opens app | No OTP needed if session valid |
| 11 | Close + reopen PWA | Session preserved |
| 12 | Logout | Session revoked |
| 13 | Login after logout | Requires fresh OTP |
| 14 | Profile details unchanged after logout/login | Data persisted correctly |
| 15 | Mobile number cannot be changed via profile edit | Read-only in profile |
| 16 | Session cookies + OTP handling | Follow security best practices |

## 4. Future Enhancements (Not in Release 1)

> [!IMPORTANT]
> The following features are explicitly deferred. The architecture must remain extensible to support them in future releases, but **none of these should be implemented now**.

### 4.1 Resident Membership Information
- Membership types: Owner, Tenant, Family Member
- Membership assignment during or after registration

### 4.2 Optional Resident Information
- Occupation
- Company / Business Name

### 4.3 Flat Verification
- Master list of valid blocks and flats
- Registration validation against master list
- Prevention of registration against inactive / non-existent flats

### 4.4 Resident Verification Workflow
- Registration creates a Pending membership status
- SocietyAdmin reviews applications
- Approve / Reject workflow
- Approved → access granted; Rejected/Suspended → restricted

### 4.5 Membership Management
- Multiple members per flat
- Membership history
- Owner / Tenant / Family relationship management
- Flat occupancy management

### 4.6 Additional Application Modules
- Community announcements
- Maintenance requests
- Visitor management
- Facility booking
- Marketplace / classifieds
- Payment tracking

## 5. Technology Stack

| Layer | Technology |
|-------|-----------|
| Frontend | Angular (TypeScript), PWA |
| Backend | ASP.NET Core Web API (.NET 8+) |
| Database | PostgreSQL |
| ORM | Entity Framework Core (Code First) |
| Authentication | OTP-based, Secure HttpOnly Cookies |
| Hosting | To be determined |

## 6. Non-Functional Requirements

- **Security:** OTPs hashed before storage. Refresh tokens hashed. No plaintext secrets. Rate limiting on OTP endpoints. HTTPS enforced.
- **Performance:** OTP delivery within 10 seconds. API response times < 500ms for auth endpoints.
- **Accessibility:** WCAG 2.1 AA compliance for all screens.
- **PWA:** Installable, offline-capable shell, push notification ready.
- **Mobile-first:** Designed primarily for mobile viewports.
