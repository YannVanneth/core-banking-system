# 05 — Security: JWT Auth, Refresh Token Rotation, RBAC & API Hardening

- **Status:** Implemented on `develop` *(ready for commit)*
- **Date:** 2026-12-30
- **Key Files:**
  - `Domain/Enums/UserRole.cs`, `Domain/Entities/User.cs`, `Domain/Entities/RefreshToken.cs`
  - `Domain/Exceptions/`: `UnauthorizedException.cs`, `ForbiddenException.cs`, `AccountLockedException.cs`
  - `Application/Common/Security/AuthPolicies.cs`, `Application/Common/Dtos/AuthDtos.cs`
  - `Application/Interfaces/`: `IAuthService.cs`, `ICurrentUserService.cs`, `IPasswordHasher.cs`, `ITokenService.cs`
  - `Application/Features/AuthService.cs`
  - `Infrastructure/Security/`: `PasswordHasher.cs`, `JwtTokenService.cs`, `CurrentUserService.cs`, `JwtOptions.cs`, `CorsOptions.cs`, `BootstrapAdminOptions.cs`, `SecuritySeeder.cs`
  - `Infrastructure/Persistence/Configurations/`: `UserConfiguration.cs`, `RefreshTokenConfiguration.cs`
  - `Infrastructure/Persistence/Migrations/20261230042600_AddSecurityEntities.cs`
  - `Api/Endpoints/AuthController.cs` + `[Authorize]` policies on all existing controllers
  - `Api/Middleware/SecurityHeadersMiddleware.cs`, `Api/Middleware/GlobalExceptionHandler.cs`
  - `Api/Security/RateLimitingExtensions.cs`, `Api/OpenApi/BearerSecuritySchemeTransformer.cs`

---

## 1. Custom `User` + `RefreshToken` Entities vs. ASP.NET Core Identity

### Why?
A Core Banking API needs clean, auditable identity principals with explicit roles (`Customer`, `Teller`, `Admin`), an optional 1:1 link to a banking `Customer`, account lockout protection, and revocable refresh sessions — without coupling the Domain layer to framework-specific base classes or generating 7+ unused `AspNet*` tables.

### How It Works
- `User` (`users` table) owns normalized email, PBKDF2-SHA512 password hash, `UserRole`, optional `CustomerId` (unique filtered index), `IsActive`, `FailedLoginAttempts`, `LockoutEnd`, `LastLoginAt`, and `ConcurrencyStamp`.
- `RefreshToken` (`refresh_tokens` table) stores only the **SHA-256 hash** (`TokenHash`) of an opaque 64-byte random token, never the raw token, plus a `TokenFamilyId` to track rotation chains.
- `ICurrentUserService` exposes strongly-typed caller claims (`UserId`, `Email`, `Role`, `CustomerId`, `IsStaff`, `PerformedBy`, `IpAddress`, `UserAgent`) so application services can enforce resource ownership and record real identities in `AuditLog`.

### Approaches Compared (3 Approaches)

| Approach | Pros | Cons |
| :--- | :--- | :--- |
| **1. Custom `User` + `RefreshToken` Domain Entities (Chosen)** | Zero external dependencies in `Domain`; clean schema (`users`, `refresh_tokens`); explicit `User` ↔ `Customer` link; full control over token rotation and reuse detection. | Must build and maintain password policy, lockout, and MFA primitives explicitly. |
| **2. ASP.NET Core Identity (`IdentityDbContext`)** | Batteries-included (lockout, 2FA/TOTP, email confirmation, recovery codes). | Pulls `Microsoft.AspNetCore.Identity` into persistence/domain; adds 7 `AspNet*` tables; awkward to keep Clean Architecture boundaries pure. |
| **3. External OIDC / OAuth2 IdP (Keycloak / Auth0 / Entra ID)** | Enterprise SSO, centralized MFA/passkeys, zero password storage in the banking API. | Requires operating or paying for an external IdP; adds operational setup before local dev works. |

**Why we chose Approach 1:** Keeps the Clean Architecture domain model pure and transparent while delivering production-grade JWT + refresh token rotation out of the box.

---

## 2. Password Hashing & Timing-Attack Mitigation (`PasswordHasher.cs`)

### Why?
Passwords must never be stored in plaintext or fast hashes (MD5/SHA-256). Even with strong hashing, skipping hash verification when an email doesn't exist leaks whether an email is registered via response timing differences.

### How It Works
- **PBKDF2-HMAC-SHA512** with **210,000 iterations** (OWASP recommendation), a **16-byte cryptographic salt** (`RandomNumberGenerator.GetBytes`), and a **32-byte subkey**, stored in a versioned format: `v1.<iterations>.<base64Salt>.<base64Hash>`.
- Constant-time comparison via `CryptographicOperations.FixedTimeEquals`.
- When `LoginAsync` does not find an email (or the user is inactive), it calls `passwordHasher.VerifyDummy(request.Password)` so response latency matches a real user lookup, and always returns the same generic `"Invalid email or password."` error.

---

## 3. Short-Lived JWTs + Refresh Token Rotation with Reuse Detection

### Why?
Stateless JWTs cannot be revoked individually before they expire. Keeping access tokens short-lived (**15 minutes**) while persisting revocable refresh tokens (**7 days**) limits blast radius without hitting the database on every API read.

### How It Works
1. **Strict JWT validation (`Infrastructure/DependencyInjection.cs`):**
   - Pins `ValidAlgorithms = [SecurityAlgorithms.HmacSha256]` (blocks `alg: none` and algorithm confusion).
   - Tight `ClockSkew = TimeSpan.FromSeconds(30)` (instead of the 5-minute default).
   - `MapInboundClaims = false` with explicit `NameClaimType = "sub"` and `RoleClaimType = "role"`.
   - `JwtOptions` validated at startup (`ValidateDataAnnotations().ValidateOnStart()`), requiring `SigningKey` >= 32 chars (256 bits).
   - Custom `JwtBearerEvents` (`OnChallenge` / `OnForbidden`) emit consistent RFC 9110 `ProblemDetails` JSON for `401` and `403`.
2. **Refresh Token Rotation & Reuse Detection (`AuthService.RefreshAsync`):**
   - Every `/api/v1/auth/refresh` revokes the presented token (`ReplacedByTokenHash`) and issues a fresh token sharing the same `TokenFamilyId`.
   - If an **already-revoked** refresh token is ever presented again (indicating either the attacker or the victim replayed a stolen token), `AuthService` immediately **revokes the entire `TokenFamilyId`**, writes a `RefreshTokenReuseDetected` `AuditLog`, and returns `401 Unauthorized`.
3. **Password Change Session Invalidation:**
   - `/api/v1/auth/change-password` revokes **all** active refresh tokens for that user inside the same database transaction.

---

## 4. Deny-by-Default RBAC & Controller Policies

### Why?
Forgetting `[Authorize]` on one newly added endpoint in a banking API is a critical vulnerability.

### How It Works
- `app.MapControllers().RequireAuthorization()` makes **every endpoint require authentication by default** unless explicitly marked `[AllowAnonymous]` (`/auth/register`, `/auth/login`, `/auth/refresh`).
- Public `/api/v1/auth/register` **always** assigns `UserRole.Customer` and never accepts a caller-supplied `Role` or `CustomerId` (preventing privilege escalation and IDOR).
- Granular policies in `AuthPolicies`:
  - `RequireAdmin` (`Admin`): `/api/v1/audit-logs/*`, `POST /api/v1/auth/staff`
  - `RequireStaff` (`Admin`, `Teller`): customer onboarding & lifecycle, opening/freezing/blocking/closing accounts, teller deposits, transaction reversals, global listing endpoints
  - `RequireAuthenticated` (`Admin`, `Teller`, `Customer`): self-service endpoints (`/auth/me`, `/auth/logout`, `/auth/change-password`, account/transaction reads, withdrawals, transfers — with per-customer ownership checks enforced in Application services).

---

## 5. Defense-in-Depth Hardening (Lockout, Rate Limiting, Headers, CORS, OpenAPI)

### Account Lockout (`User.RecordFailedLogin`)
- 5 consecutive failed logins lock the account for **15 minutes**, returning `423 Locked` (`ProblemDetails` with `lockedUntil` extension) and logging `AccountLocked` in `audit_logs`.

### Rate Limiting (`Api/Security/RateLimitingExtensions.cs`)
- **Middleware order matters:** `UseAuthentication()` runs **before** `UseRateLimiter()` so authenticated traffic is partitioned by `user:<id>` instead of sharing an office/NAT IP bucket, while anonymous auth endpoints partition by remote IP.
- **Policies:**
  - `auth` (login/register/refresh/change-password): **10 req / min / IP** (sliding window)
  - `transactions` (deposit/withdraw/transfer/reverse): **30 req / min / user**
  - Global baseline: **100 req / min / user or IP**
  - Rejections return `429 Too Many Requests` with `Retry-After` header and RFC 9110 `ProblemDetails`.

### Security Headers, CORS & OpenAPI Bearer Auth
- `SecurityHeadersMiddleware` strips `Server`/`X-Powered-By` (alongside `Kestrel.AddServerHeader = false`) and sets `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, `Permissions-Policy`, plus `Cache-Control: no-store` and strict `Content-Security-Policy` on `/api/*` responses.
- `CorsOptions` enforces an explicit origin allowlist (`Cors:AllowedOrigins`) — empty (deny all cross-origin browser requests) by default in `appsettings.json`.
- `BearerSecuritySchemeTransformer` registers the HTTP Bearer JWT scheme in `.NET 10`'s `Microsoft.OpenApi` v2 document so `/swagger` displays the **Authorize** button automatically.
- `SecuritySeeder.SeedBootstrapAdminAsync` is disabled by default (`Security:BootstrapAdmin:Enabled = false`) and guarded with `!EF.IsDesignTime` so EF tooling is never affected.
