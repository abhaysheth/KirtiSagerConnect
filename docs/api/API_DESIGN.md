# Kirtisagar Connect — API Design

**Version:** 1.0

## Release 5 contracts

All routes below are relative to /api/v1, require active cookie sessions and return no-store. Writes require X-KSC-Request: 1. Unknown JSON fields are rejected; owner/organizer/publisher IDs come from the session. Scoped ProblemDetails includes code/status/detail. Use 400 validation (including existing image decoder failures), 401 invalid session, 403 missing publisher/CSRF permission, 404 unavailable content, 409 version/capacity/retry conflict, 413 oversized request and 429 rate limit. Pages default to 12, cap at 50, and page numbers cap at 10000.

| Method/path | Behavior |
| --- | --- |
| GET /dashboard/summary | unreadNoticeCount, importantNotice, upcomingEvent, canPublishNotices; no participant/contact data |
| GET /notices; /notices/manage | Active feed or publisher history; q/category/priority/isRead/page/pageSize |
| GET /notices/{id}; /notices/unread-count | Visible detail or current active unread count |
| POST /notices; PUT /notices/{id} | category/priority/title/description/isPinned/expiresAt/clientRequestId; concurrencyVersion on edit |
| PATCH /notices/{id}/status | concurrencyVersion; terminal archive |
| PUT /notices/{id}/read | Idempotent current-user read mark; returns unreadCount |
| GET /events; /events/mine; /events/attending; /events/manage | q/category/isOfficial/period=upcoming,ongoing,past,all/participation=Going,Interested/page/pageSize; manage is publisher-only |
| GET /events/{id} | Detail, permitted contact, counts, myParticipation, canManage/canEdit/canParticipate and photos |
| POST /events; PUT /events/{id} | isOfficial/category/title/description/venue/startsAt/endsAt/rsvpDeadline/maximumParticipants/contactPreference/clientRequestId/version; type immutable after creation |
| PATCH /events/{id}/status | status=Cancelled,Archived and concurrencyVersion |
| PUT /events/{id}/participation; DELETE same | status=Going,Interested or withdrawal; returns updated event/counts/current choice |
| GET /carpool/listings; /carpool/listings/mine | pickup/destination/listingType/scheduleType/status/page/pageSize |
| GET /carpool/listings/{id} | Detail with explicit contact consent and nextDeparture in UTC |
| POST /carpool/listings; PUT /carpool/listings/{id} | listingType/scheduleType/pickupLocation/destination/departureDate/departureTime/recurringWeekdays/returnTime/seats/costSharingPreference/description/contactPreference/clientRequestId/version |
| PATCH /carpool/listings/{id}/status | status=Closed,Archived and concurrencyVersion |
| POST /carpool/listings/{id}/renew | concurrencyVersion; expired recurring owner listings only |
| POST /events/{id}/reports; /carpool/listings/{id}/reports | reason/optional description; idempotent private receipt; resident events only |

In the table, version means the JSON property concurrencyVersion. Create retries reuse clientRequestId and identical canonical content; changed content with the same key conflicts. Event times are ISO-8601 instants; carpool uses date YYYY-MM-DD, time HH:mm:ss and weekday mask Sunday=1…Saturday=64, interpreted in Asia/Kolkata. Contact choice None/Call/WhatsApp/Both; events default None and carpool rejects None. List responses omit phone numbers and participant identities.

Notice sorting: pinned, priority, published descending, ID. Events sort start ascending (past descending), ID. Carpool sorts computed next local departure date/time, ID; owner history newest. Only Going consumes a place; event transactions serialize capacity/lifecycle and repeat requests never consume duplicates. Notice expiry and ride expiry work without a worker. Archived history is restricted to the owner or current official-content publisher.

For both /notices/{id}/images and /events/{id}/images: GET lists private photo descriptors; POST multipart file/concurrencyVersion/clientRequestId uploads; GET /{imageId} reads authorized bytes; DELETE /{imageId} uses If-Match version. Notices also PUT /images/order with complete imageIds/concurrencyVersion. Notices allow three images, events one replaceable cover; 5 MB input, JPEG/PNG/WebP decoding/re-encoding. Mutations return updated parent/version. Carpool has no image routes. There is no permission-assignment or resident report-reading endpoint.

## Release 4 Community contracts

Base /api/v1/community. All requests require active cookie authentication; writes require X-KSC-Request: 1. Responses are no-store/nosniff. Community errors use application/problem+json (status/title/detail/instance/code; validation responses include errors). Existing API error contracts remain unchanged.

| Method | Path | Purpose |
| --- | --- | --- |
| GET | /posts, /posts/mine | Feed or own history: q, filter, postType, status, page/pageSize |
| GET | /posts/{id} | Detail with allowed contact actions, counts and likedByMe |
| POST | /posts | postType/title/description/contactPreference/clientRequestId |
| PUT | /posts/{id} | Editable input plus concurrencyVersion |
| PATCH | /posts/{id}/status | status/concurrencyVersion |
| GET | /posts/{id}/comments | Optional parentCommentId plus page/pageSize |
| POST | /posts/{id}/comments | content/parentCommentId/clientRequestId |
| PUT | /posts/{id}/comments/{commentId} | content/concurrencyVersion |
| DELETE | /posts/{id}/comments/{commentId} | Logical archive; If-Match version |
| PUT / DELETE | /posts/{id}/like | Idempotent like/unlike; returns likeCount/likedByMe |
| POST | /posts/{id}/images | Multipart file/concurrencyVersion/clientRequestId |
| GET / DELETE | /posts/{id}/images/{imageId} | Private image/read or reference removal; DELETE requires If-Match |
| PUT | /posts/{id}/images/order | Complete imageIds/concurrencyVersion |
| POST | /posts/{id}/reports | reason/optional description; private receipt |
| POST | /posts/{id}/comments/{commentId}/reports | Report a visible comment belonging to this post |

Feed filters: all/discussion/questions/help/lost-found/suggestions. Feed pages default to 12, comments to 20; both cap at 50 and page 10000. Roots and replies are separately bounded. Feeds exclude Archived; My Posts includes history. Contact preference None/Call/WhatsApp/Both defaults to None; only detail responses with explicit consent carry contactNumber.

Same-key/same-payload retries return the existing resource (POST posts returns 201 with the existing Location); changed payloads return 409. Ownership comes only from the session. Unavailable/nonowned resources return 404; stale versions and invalid transitions return 409; validation 400; missing session 401; missing mutation header 403; rate limit 429 with Retry-After. New comments/edits require Active; authors can remove their comments on visible Resolved posts. Archived-parent replies remain readable as bounded threads.

## Release 3 Marketplace contracts

All routes below are under /api/v1/marketplace, require an active session and return Cache-Control: no-store. Mutations require X-KSC-Request: 1. Unknown JSON fields are rejected; ownership always comes from the session.

| Method | Path | Behavior |
| --- | --- | --- |
| GET | /categories | Active seeded database categories |
| GET | /listings | Visible Active/Reserved entries, excluding elapsed expiry |
| GET | /listings/mine | Owner history, optionally filtered by status |
| GET | /listings/{id} | Visible detail or owner's historical detail |
| POST | /listings | Validate and publish immediately; 201 with Location |
| PUT | /listings/{id} | Edit own Active/Reserved entry with version |
| PATCH | /listings/{id}/status | Body: status and version |
| POST | /listings/{id}/renew | Body: version; expired entries only |
| POST | /listings/{id}/images | Multipart file and version; returns updated listing |
| DELETE | /listings/{id}/images/{imageId}?version=... | Remove own editable image reference |
| PUT | /listings/{id}/images/order | Body: imageIds (complete ordered set) and version |
| GET | /listings/{id}/images/{imageId} | Authorized private JPEG response |

Browse query: q, categoryId, listingType, condition, minPrice, maxPrice, sort (newest/price-asc/price-desc), page (1–10000), pageSize (1–50; default 12). Mine also accepts status. Response: items, total, page, pageSize. Null-price entries sort last. Prices are INR.

Listing input includes listingType, categoryId, title, description, price, isNegotiable, itemCondition, expectedExchangeItem, contactNumber, whatsAppNumber, contactPreference, and version on edits. Listing types: ForSale/GiveAway/LookingToBuy/Exchange. Conditions: New/LikeNew/Good/Fair. Contact preference: Call/WhatsApp/Both. Omitted contact defaults to registered mobile; alternate values must normalize to E.164.

400 indicates validation/invalid transition, 401 invalid session, 403 missing mutation header, 404 unavailable/nonowned resource, 409 stale version and 429 submission limit. Owners can archive historical entries; only expired entries renew. Other residents cannot see completed, expired or archived records/photos. See ../RELEASE-3.md for conditional validation and lifecycle details.
**Last Updated:** 2026-11-27
**Base URL:** `/api/v1`
**Authentication:** OTP-based with Secure HttpOnly cookie sessions

---

## 1. API Overview

```mermaid
flowchart LR
    subgraph Auth["Authentication Endpoints"]
        A["POST /auth/send-otp"]
        B["POST /auth/register"]
        C["POST /auth/login"]
        D["GET /auth/me"]
        E["POST /auth/logout"]
    end

    A --> B
    A --> C
    B --> D
    C --> D
    D --> E
```

## 2. Endpoints

---

### 2.1 POST `/api/v1/auth/send-otp`

**Purpose:** Send a 6-digit OTP to a mobile number for Registration or Login.

**Authentication:** None

**Request Body:**
```json
{
  "mobileNumber": "+919876543210",
  "purpose": "Registration"
}
```

| Field | Type | Required | Validation |
|-------|------|----------|------------|
| mobileNumber | string | Yes | Valid E.164 format |
| purpose | string | Yes | `Registration` or `Login` |

**Business Logic:**
1. Normalize mobile number to E.164 format.
2. If `purpose` is `Registration`:
   - Check if mobile number already exists in `Users` table.
   - If exists → return `409 Conflict` with message directing to Login.
3. If `purpose` is `Login`:
   - Check if mobile number exists in `Users` table.
   - If not found → return `404 Not Found` with message directing to Register.
   - Check if account is active.
   - If not active → return `403 Forbidden`.
4. Generate a cryptographically random 6-digit OTP.
5. Hash the OTP (HMAC-SHA256).
6. Create an `OtpChallenges` record with 5-minute expiry.
7. Send OTP to mobile number via SMS gateway.
8. Return the `OtpChallengeId`.

**Rate Limiting:**
- Max 5 OTP requests per mobile number per 15 minutes.
- Max 10 OTP requests per IP per 15 minutes.

**Success Response — 200 OK:**
```json
{
  "otpChallengeId": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
  "expiresInSeconds": 300,
  "message": "OTP sent successfully."
}
```

**Error Responses:**

| Code | Condition | Body |
|------|-----------|------|
| 400 | Invalid input | `{ "error": "VALIDATION_ERROR", "message": "..." }` |
| 404 | Login with unregistered mobile | `{ "error": "USER_NOT_FOUND", "message": "No account found. Please register." }` |
| 409 | Registration with existing mobile | `{ "error": "USER_ALREADY_EXISTS", "message": "An account with this mobile number already exists. Please login." }` |
| 403 | Account inactive | `{ "error": "ACCOUNT_INACTIVE", "message": "Account is not active." }` |
| 429 | Rate limit exceeded | `{ "error": "RATE_LIMIT_EXCEEDED", "message": "Too many OTP requests. Try again later." }` |

---

### 2.2 POST `/api/v1/auth/register`

**Purpose:** Verify the registration OTP and create a new user account with resident profile.

**Authentication:** None

**Request Body:**
```json
{
  "fullName": "Abhay Sharma",
  "blockNumber": "A",
  "flatNumber": "101",
  "mobileNumber": "+919876543210",
  "otpChallengeId": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
  "otp": "123456"
}
```

| Field | Type | Required | Validation |
|-------|------|----------|------------|
| fullName | string | Yes | 2–200 characters |
| blockNumber | string | Yes | 1–20 characters |
| flatNumber | string | Yes | 1–20 characters |
| mobileNumber | string | Yes | Valid E.164 format |
| otpChallengeId | string (UUID) | Yes | Valid UUID |
| otp | string | Yes | Exactly 6 digits |

**Business Logic:**
1. Normalize mobile number to E.164.
2. Look up `OtpChallenges` by `otpChallengeId`.
3. Validate:
   - Challenge exists and is not consumed.
   - Challenge purpose is `Registration`.
   - Challenge mobile number matches request mobile number.
   - Challenge has not expired (`ExpiresAt > now()`).
   - Attempts < 3.
4. Increment `Attempts`.
5. Verify OTP hash matches.
   - If mismatch → return `401 Unauthorized`.
6. Mark challenge as consumed.
7. Check if mobile number already exists in `Users`.
   - If exists → return `409 Conflict`.
8. **Within a transaction:**
   a. Create `Users` record (`IsMobileVerified = true`, `IsActive = true`).
   b. Create `ResidentProfiles` record with `FullName`, `BlockNumber`, `FlatNumber`.
   c. Assign `Resident` role.
   d. Create `AuthenticationSessions` record.
9. Set Secure, HttpOnly refresh token cookie.
10. Return user profile and session info.

**Success Response — 201 Created:**
```json
{
  "user": {
    "id": "...",
    "mobileNumber": "+919876543210",
    "fullName": "Abhay Sharma",
    "blockNumber": "A",
    "flatNumber": "101",
    "isActive": true
  },
  "message": "Registration successful."
}
```

**Error Responses:**

| Code | Condition | Body |
|------|-----------|------|
| 400 | Invalid input / validation failure | `{ "error": "VALIDATION_ERROR", "message": "..." }` |
| 401 | Invalid OTP | `{ "error": "INVALID_OTP", "message": "The OTP entered is incorrect." }` |
| 404 | OTP challenge not found | `{ "error": "CHALLENGE_NOT_FOUND", "message": "OTP challenge not found or expired." }` |
| 409 | Mobile already registered | `{ "error": "USER_ALREADY_EXISTS", "message": "An account with this mobile number already exists." }` |
| 410 | OTP expired | `{ "error": "OTP_EXPIRED", "message": "OTP has expired. Please request a new one." }` |
| 429 | Max attempts exceeded | `{ "error": "MAX_ATTEMPTS_EXCEEDED", "message": "Too many incorrect attempts. Request a new OTP." }` |

---

### 2.3 POST `/api/v1/auth/login`

**Purpose:** Verify the login OTP for an existing user and establish an authenticated session.

**Authentication:** None

**Request Body:**
```json
{
  "mobileNumber": "+919876543210",
  "otpChallengeId": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
  "otp": "123456"
}
```

| Field | Type | Required | Validation |
|-------|------|----------|------------|
| mobileNumber | string | Yes | Valid E.164 format |
| otpChallengeId | string (UUID) | Yes | Valid UUID |
| otp | string | Yes | Exactly 6 digits |

**Business Logic:**
1. Normalize mobile number to E.164.
2. Look up `OtpChallenges` by `otpChallengeId`.
3. Validate:
   - Challenge exists and is not consumed.
   - Challenge purpose is `Login`.
   - Challenge mobile number matches request mobile number.
   - Challenge has not expired.
   - Attempts < 3.
4. Increment `Attempts`.
5. Verify OTP hash matches.
   - If mismatch → return `401 Unauthorized`.
6. Mark challenge as consumed.
7. Look up `Users` by mobile number.
   - If not found → return `404 Not Found`.
   - If not active → return `403 Forbidden`.
8. Create `AuthenticationSessions` record.
9. Set Secure, HttpOnly refresh token cookie.
10. Return user profile and session info.

**Success Response — 200 OK:**
```json
{
  "user": {
    "id": "...",
    "mobileNumber": "+919876543210",
    "fullName": "Abhay Sharma",
    "blockNumber": "A",
    "flatNumber": "101",
    "isActive": true
  },
  "message": "Login successful."
}
```

**Error Responses:**

| Code | Condition | Body |
|------|-----------|------|
| 400 | Invalid input | `{ "error": "VALIDATION_ERROR", "message": "..." }` |
| 401 | Invalid OTP | `{ "error": "INVALID_OTP", "message": "The OTP entered is incorrect." }` |
| 403 | Account inactive | `{ "error": "ACCOUNT_INACTIVE", "message": "Account is not active." }` |
| 404 | User/challenge not found | `{ "error": "...", "message": "..." }` |
| 410 | OTP expired | `{ "error": "OTP_EXPIRED", "message": "OTP has expired. Please request a new one." }` |
| 429 | Max attempts exceeded | `{ "error": "MAX_ATTEMPTS_EXCEEDED", "message": "..." }` |

---

### 2.4 GET `/api/v1/auth/me`

**Purpose:** Return the authenticated user's profile and session information. Used by the frontend on app startup to check session validity.

**Authentication:** Required (Secure HttpOnly cookie)

**Request:** No body. Session identified by cookie.

**Business Logic:**
1. Extract session token from HttpOnly cookie.
2. Look up `AuthenticationSessions` by token hash.
3. Validate:
   - Session exists and is not revoked (`RevokedAt IS NULL`).
   - Session has not expired (`ExpiresAt > now()`).
   - Associated user is active.
4. Update `LastUsedAt`.
5. Optionally refresh the session token if nearing expiry (sliding window).
6. Return user profile.

**Success Response — 200 OK:**
```json
{
  "user": {
    "id": "...",
    "mobileNumber": "+919876543210",
    "fullName": "Abhay Sharma",
    "blockNumber": "A",
    "flatNumber": "101",
    "isActive": true,
    "roles": ["Resident"]
  },
  "session": {
    "expiresAt": "2026-12-27T10:00:00Z",
    "lastUsedAt": "2026-11-27T10:00:00Z"
  }
}
```

**Error Responses:**

| Code | Condition | Body |
|------|-----------|------|
| 401 | No cookie / invalid / expired / revoked session | `{ "error": "UNAUTHORIZED", "message": "Session invalid or expired." }` |

---

### 2.5 POST `/api/v1/auth/logout`

**Purpose:** Revoke the active authentication session and clear the authentication cookie.

**Authentication:** Required (Secure HttpOnly cookie)

**Request:** No body required.

**Business Logic:**
1. Extract session token from HttpOnly cookie.
2. Look up `AuthenticationSessions` by token hash.
3. Set `RevokedAt = now()`.
4. Clear the HttpOnly cookie in the response (set expired cookie).
5. Return success.

**Success Response — 200 OK:**
```json
{
  "message": "Logged out successfully."
}
```

**Error Responses:**

| Code | Condition | Body |
|------|-----------|------|
| 401 | No valid session | `{ "error": "UNAUTHORIZED", "message": "No active session." }` |

---

## 3. Common Standards

### 3.1 Error Response Format

All errors follow a consistent structure:
```json
{
  "error": "ERROR_CODE",
  "message": "Human-readable description.",
  "details": {}
}
```

The `details` field is optional and may contain field-level validation errors:
```json
{
  "error": "VALIDATION_ERROR",
  "message": "One or more fields are invalid.",
  "details": {
    "fullName": "Full name is required.",
    "mobileNumber": "Invalid mobile number format."
  }
}
```

### 3.2 Mobile Number Normalization

All mobile numbers are normalized to E.164 format before processing:
- Input: `9876543210`, `09876543210`, `+919876543210`
- Stored as: `+919876543210`
- Default country code: `+91` (India)

### 3.3 Security Headers

All responses include:
- `X-Content-Type-Options: nosniff`
- `X-Frame-Options: DENY`
- `Strict-Transport-Security: max-age=31536000; includeSubDomains`
- `Content-Security-Policy: default-src 'self'`

### 3.4 Cookie Configuration

The authentication cookie is configured as:
```
Set-Cookie: ksc_session=<token>; Path=/; HttpOnly; Secure; SameSite=Lax; Max-Age=2592000
```

| Attribute | Value | Rationale |
|-----------|-------|-----------|
| HttpOnly | Yes | Prevents JavaScript access |
| Secure | Yes | Only sent over HTTPS |
| SameSite | Lax | CSRF protection while allowing navigation |
| Max-Age | 2592000 (30 days) | Persistent across browser restarts |
| Path | / | Available to all app routes |

### 3.5 OTP Security

| Parameter | Value |
|-----------|-------|
| OTP Length | 6 digits |
| OTP Expiry | 5 minutes |
| Max Attempts | 3 per challenge |
| Rate Limit | 5 per mobile per 15 min |
| Storage | HMAC-SHA256 hash only |
| Reuse | Not allowed (consumed flag) |
| Replay | Prevented (challenge binding) |

## 4. Future API Endpoints (Not in Release 1)

> [!NOTE]
> These endpoints are planned for future releases and should NOT be implemented now.

- `GET /api/v1/admin/residents/pending` — List pending registrations
- `POST /api/v1/admin/residents/{id}/approve` — Approve a registration
- `POST /api/v1/admin/residents/{id}/reject` — Reject a registration
- `GET /api/v1/flats` — List all flats from master table
- `PUT /api/v1/profile/membership` — Update membership type
- `PUT /api/v1/profile` — Update profile details (occupation, company, etc.)
