## Centralized Identity Integration Guide

This guide explains how company applications should integrate with the centralized identity API to obtain **app-scoped JWTs** (Option 1) and how APIs should validate them.

### Key rules (Option 1)
- The calling app must identify **which application** it wants a token for using **`appKey`**.
- The issued JWT will include:
  - `iss`: Central identity issuer
  - `aud`: the application API audience (from the app registry)
  - repeated claim type `perm`: only permissions belonging to that app
- APIs must validate `iss` and `aud` and then authorize using `perm`.

---

## 1) Register/sync permissions for an app (dynamic catalog)

### Endpoint
- `POST /api/v1/apps/{appKey}/permissions:sync`

### Behavior
- If the app does not exist yet:
  - you must provide `audience` in the request body to create the app.
- For each permission:
  - creates it if missing
  - updates `description`/`group` metadata if changed

### Example request body

```json
{
  "audience": "logitrax-api",
  "permissions": [
    { "name": "Perm.Products.View", "description": "View Products", "group": "LogiTrax" },
    { "name": "Perm.Products.Create", "description": "Create Products", "group": "LogiTrax" }
  ]
}
```

---

## 2) Login (get app-scoped access token + refresh token)

### Endpoint
- `POST /api/v1/token/login`

### Request body
- `userName`: username or email
- `password`: password
- `appKey`: the logical application key (example: `LogiTrax`)

```json
{
  "userName": "admin@local",
  "password": "Admin123!",
  "appKey": "LogiTrax"
}
```

### Response body
Returns:
- `jwt` + `jwtExpiryDate`
- `refreshToken` + `refreshTokenExpiryDate`

Store refresh tokens securely (HTTP-only cookies for MVC apps, secure storage for desktop/mobile).

---

## 3) Refresh token (rotate refresh token + issue new JWT)

### Endpoint
- `POST /api/v1/token/refresh-token`

### Request body

```json
{
  "currentJwt": "<old_access_token>",
  "currentRefreshToken": "<refresh_token>"
}
```

### Behavior
- Central identity infers the app from `aud` in the provided JWT.
- Validates the refresh token is:
  - present
  - belongs to the same user/app
  - not revoked
  - not expired
- Issues a new JWT and a **rotated refresh token**.

---

## 4) What each API must validate (resource server rules)

When an app calls its API with `Authorization: Bearer <jwt>`, the API must:
- Validate JWT signature using the centralized identity signing key.
- Validate:
  - `iss` == configured issuer (central identity)
  - `aud` == the API’s configured audience (e.g. `logitrax-api`)
  - token is not expired
- Authorization:
  - require `perm` claim values, e.g. `Perm.Products.View`
  - keep the LogiTrax pattern: `[ShouldHavePermission(action, feature)]` which maps to `Perm.<Feature>.<Action>`

---

## 5) Local dev bootstrap (defaults)

The identity API seeds on startup:
- Default app:
  - `appKey`: `LogiTrax`
  - `audience`: `logitrax-api`
- Admin user:
  - email/username: `admin@local`
  - password: `Admin123!`

Update `JwtSettings:Secret` and seed credentials in `src/CentralizedAccessManagement.IdentityApi/appsettings.json` for your environment.

