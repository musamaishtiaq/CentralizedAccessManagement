# Spec Doc — Centralized Identity (Single Source of Truth) with App‑Scoped Tokens (Option 1)

## 1) Problem statement
Today, each application maintains its own Identity (users/roles/permissions) and issues tokens locally. This causes duplication, inconsistent access control, and hard-to-manage permission growth across multiple company applications.

We need **one centralized Identity system** that becomes the **single source of truth** for:
- Users
- Roles
- App-specific permissions (dynamic registry)
- Token issuance **for a specific application**, where the issued token contains **only that application’s permissions**.

---

## 2) Goals
- **Single Identity server** for the company used by multiple applications.
- **App-aware login/token issuance**: when a user logs in from an app, the identity server knows *which app* it is and issues a token for that app.
- **App-scoped permissions in token**: token includes claim type `perm` containing **only** permissions belonging to that app.
- **Dynamic permission catalog**: apps can publish/update (“upsert”) their permission definitions into the central store without manual DB scripting.
- **Follow LogiTrax patterns** to reduce migration risk:
  - permission naming format: `Perm.<Feature>.<Action>`
  - permission claim type: `perm`
  - app-side enforcement with `[ShouldHavePermission(action, feature)]` continues to work.

---

## 3) Non-goals (for first iteration)
- Cross-company federation / external IdPs (can be added later).
- Advanced ABAC/policy engine beyond role/permission claims.
- One token that contains permissions for multiple apps (explicitly not chosen).

---

## 4) Current baseline (LogiTrax reference behavior)

### 4.1 Solution structure (LogiTrax)
- `LogiTrax.Web`: MVC Web UI using **cookie auth** session.
- `LogiTrax.WebPI` / `LogiTrax.WebAPI`: API using **JWT bearer**.
- `LogiTrax.Application`: MediatR + FluentValidation pipeline.
- `LogiTrax.Infrastructure`: EF Core, Identity, JWT issuance, permissions, services.
- `LogiTrax.Domain`: entities.

### 4.2 Authentication in LogiTrax
- Web UI calls API `POST /api/v1/token/login` to obtain `TokenResponse` (JWT + refresh token).
- Web UI stores JWT/refresh in cookies via `ITokenProvider`.
- Web UI adds Bearer token to API requests and refreshes when near-expiry.

### 4.3 Authorization in LogiTrax (permissions)
- Permission naming: `Perm.<Feature>.<Action>` via `LogiTraxPermission.NameFor(...)`
- Permission claim type: `perm` (`ClaimConstants.Permission = "perm"`)
- Enforcement: `[ShouldHavePermission(action, feature)]`
- Handler checks: user has claim `perm == requiredPermission`.

### 4.4 LogiTrax feature set (modules)
Actions: `View`, `Create`, `Edit`, `Delete`, plus special: `ReadSSCC`, `Roles`, `Permissions`

Features:
- Users, Roles
- CompanyPrefixes, Skus, Products, PackagingLines
- Customers, Drivers
- ProductionOrders, TransferOrders (plus SSCC read)
- AuditTrails
(UI grouped by MVC Areas: Administration/Configuration/Operations/Reports/Identity/Dashboard/Settings)

---

## 5) Proposed architecture (Central Identity + app-specific tokens)

### 5.1 Core components
- **Central Identity Server (Authorization Server / IdP)**:
  - login, user management
  - issues JWT access tokens (+ refresh tokens if required)
  - stores all apps, permissions, roles centrally
- **Applications (Clients)**:
  - each company app (e.g., LogiTrax Web, CAM Web, Desktop clients)
  - authenticates via central IdP
- **APIs (Resources)**:
  - each app’s backend API validates tokens from central IdP
  - authorizes using `perm` claims

### 5.2 App identification (how IdP knows “which app”)
When login is initiated, the calling app identifies itself using:
- **`client_id`** (primary)
- and token is minted for an app-specific **audience/resource** (recommended):
  - `aud = logitrax-api` (example)
This ensures a token is not only “from the user” but also “for the target app API”.

### 5.3 Token contents (must-have)
Access token includes:
- `iss` (issuer: central IdP)
- `aud` (target API audience for the app)
- user identity claims (sub/uid/email/name as needed)
- **`perm` claims**: list of permission strings filtered to the app
- optional: `role` claims (not required if `perm` is sufficient)

### 5.4 Permission filtering rule (Option 1)
At token issuance time:

1. Determine requested app by `client_id` + `audience/resource`.
2. Load user’s effective permissions:
   - user → roles → role permissions (and optional direct overrides)
3. **Filter**: keep permissions where `Permission.AppId == RequestedAppId`
4. Emit filtered list as repeated claims:
   - `perm = "Perm.Products.View"`
   - `perm = "Perm.TransferOrders.ReadSSCC"`
5. Return token.

**Guarantee**: Token obtained while logging in to App A contains **no** permissions belonging to App B.

---

## 6) Central data model (conceptual)
Minimum entities:
- **Application**
  - `AppId`, `Name`, `Audience`, `IsActive`, metadata
- **Permission**
  - `PermissionId`, `AppId`, `Name`, `Description`, `Group`, `IsBasic`, etc.
- **Role**
  - `RoleId`, `Name`, `Description`
- **RolePermission**
  - `RoleId`, `PermissionId`
- **User**
  - standard identity user fields
- **UserRole**
  - `UserId`, `RoleId`

Optional (later):
- **UserPermissionOverride** (grant/deny directly)

---

## 7) Dynamic permission registration (“permission sync”)

### 7.1 Purpose
Allow each app to remain the owner of permission *definitions*, while central IdP is the owner of assignment and issuance.

### 7.2 Expected behavior
- Each app maintains a static list in code (like `LogiTraxPermissions`).
- On deployment/startup/CI:
  - app calls central IdP admin endpoint:
    - “Upsert these permissions for AppId = X”
- Central IdP:
  - inserts missing permissions
  - updates description/group metadata if changed
  - keeps stable IDs for existing permissions

---

## 8) How LogiTrax will change (migration approach)

### 8.1 API
- **Remove local login/token issuing** responsibilities from LogiTrax API.
- Configure LogiTrax API as a **resource server**:
  - validate JWT signature from central issuer
  - enforce `aud == logitrax-api`
  - keep `[ShouldHavePermission]` checks unchanged (still read `perm` claims)

### 8.2 Web UI
Two acceptable options (pick during implementation):
- **Match current UX (recommended for minimal change)**:
  - keep cookie auth for UI session
  - use central IdP to obtain access/refresh tokens
  - keep the existing pattern: bearer token to API + refresh when needed
- **Full OIDC session handling**:
  - use standard OIDC middleware
  - still call API with access token

Either way, the Web UI must request tokens for the correct app audience.

---

## 9) Sequence flows (end-to-end)

### 9.1 Interactive login (user logs in from a specific app)
- **Actor**: App (Web/SPA/Desktop) that needs access to *its* API.
- **Goal**: Central IdP issues an access token scoped to that app (audience) and containing only that app’s `perm` claims.

Flow:
- App redirects user to Central IdP login with app identity:
  - `client_id = <this-app-client-id>`
  - requested audience/resource (recommended): `aud = <this-app-api-audience>`
- User authenticates at Central IdP.
- Central IdP resolves effective permissions:
  - user → roles → role permissions (and optional direct overrides)
- Central IdP filters permissions by requested application.
- Central IdP issues tokens:
  - **access_token**: `iss = central-idp`, `aud = <app-api-audience>`, repeated claims `perm = "Perm.<Feature>.<Action>"`
  - **refresh_token** (if enabled): stored by the client in its secure mechanism.
- App establishes its local session (e.g., MVC cookie session) and stores access/refresh for API calls.

### 9.2 API request authorization (normal usage)
- **Actor**: App API (resource server).
- **Goal**: Accept only tokens intended for this API and authorize by permissions.

Flow:
- App calls API with header: `Authorization: Bearer <access_token>`.
- API validates token:
  - signature is from Central IdP
  - `iss` is Central IdP
  - **`aud` matches this API**
  - token is not expired
- API authorizes:
  - endpoint uses `[ShouldHavePermission(action, feature)]`
  - handler checks claim type `perm` contains required value (e.g., `Perm.Products.View`).

### 9.3 Access token refresh (when access token expires/near-expiry)
- **Actor**: App client (Web UI / Desktop / other).
- **Goal**: Obtain a new access token *for the same app audience* without prompting the user again.

Flow:
- Client detects access token is expired/near-expiry.
- Client calls Central IdP token endpoint using refresh token (OIDC standard):
  - provides `client_id` (and client auth as applicable)
  - provides `refresh_token`
  - requests the same audience/resource (or token server infers it from client)
- Central IdP validates refresh token and re-computes permissions.
- Central IdP filters permissions to the app and returns:
  - new **access_token** with filtered `perm` claims
  - optionally a rotated **refresh_token**
- Client updates stored tokens.

---

## 10) Implementation plan (phased, trackable)

### Phase 0 — Research baseline (Completed)
- Studied LogiTrax auth flow, refresh flow, permission scheme, module list.

### Phase 1 — Central Identity Server foundation
- Build central IdP with:
  - users, roles
  - token issuance (JWT)
  - client/app registration
  - refresh tokens (if needed)

### Phase 2 — App + permission catalog
- Add DB model for:
  - applications
  - permissions per application
  - role-permission assignment

### Phase 3 — App-scoped token issuance
- Add “requested app” detection (`client_id` + audience).
- Implement permission resolution + filtering.
- Emit `perm` claims (LogiTrax-compatible format).

### Phase 4 — Permission sync endpoint
- Implement admin API for “upsert permissions for app”.
- Implement LogiTrax permission publishing job/process.

### Phase 5 — Migrate LogiTrax
- Update LogiTrax Web to authenticate against central IdP.
- Update LogiTrax API to validate central tokens.
- Validate end-to-end: permissions and token refresh.

### Phase 6 — Rollout to other apps
- Register new apps/clients/audiences.
- Publish permissions per app.
- Migrate gradually.

---

## 11) Risks & mitigations
- **Permission leakage across apps**
  - Mitigation: strict audience model + app filter rule + tests on token claims.
- **Token too large (many permissions)**
  - Mitigation: keep permissions reasonable; consider permission grouping or reference tokens later.
- **Operational drift (permissions not synced)**
  - Mitigation: CI/startup sync + admin UI visibility of unsynced/missing permissions.

---

## 12) Status for next chat (handoff)
- **Chosen approach**: Option 1 (app-specific token issuance, app-filtered permissions).
- **Compatibility target**: LogiTrax permission pattern (`perm` claim + `Perm.<Feature>.<Action>` + `[ShouldHavePermission]`).
- **Completed**: baseline study of LogiTrax flow + module/permission scheme.
- **Next work**: build central IdP foundation + app/permission catalog + app-scoped token issuance + migration plan for LogiTrax.

