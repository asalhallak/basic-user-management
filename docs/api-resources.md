# API resources (DTO reference)

Request and response shapes for `/api/v1` endpoints. DTO classes live in `UserManagementAPI/UserManagement.API/Resources/` and are serialized with **Newtonsoft.Json** using explicit `[JsonProperty]` names (camelCase in JSON).

For example response bodies, see [api-responses.md](api-responses.md). For entity ↔ database mapping, see [domain-model.md](domain-model.md). For AutoMapper usage in controllers, see [automapper-mapping.md](automapper-mapping.md).

For short answers on where DTO classes live, `userName` (login) vs `loginName` (user records), whitespace-only validation `400`s, and duplicate `loginName` `409`s, see [faq.md — API DTOs](faq.md#where-are-api-request-and-response-dtos-defined), [faq.md — Authentication and users](faq.md#authentication-and-users), and [faq.md — API behavior](faq.md#api-behavior).

## Overview

```mermaid
flowchart LR
    subgraph auth [Auth endpoints]
        Cred[Credentials]
        Clm[Claims]
    end

    subgraph users [User endpoints]
        UR[UserResource]
        AR[AddressResource]
    end

    Login[POST /auth/login] --> Cred
    Login --> Clm
    CRUD[GET/POST/PUT /users] --> UR
    UR --> AR
```

| DTO | File | Used by |
|-----|------|---------|
| `Credentials` | `Resources/Credentials.cs` | `POST /api/v1/auth/login` request body |
| `Claims` | `Resources/Claim.cs` | `POST /api/v1/auth/login` response body |
| `UserResource` | `Resources/UserResource.cs` | All `/api/v1/users` endpoints (request and response) |
| `AddressResource` | `Resources/AddressResource.cs` | Nested `address` object on `UserResource` |

Controllers bind JSON to these types via ASP.NET Core model binding. Outbound serialization uses the same `[JsonProperty]` names, so JSON property names are stable regardless of C# property casing.

## Authentication DTOs

### `Credentials` — login request

| JSON property | C# property | Type | Notes |
|---------------|-------------|------|-------|
| `userName` | `UserName` | string | **Required** (non-empty, non-whitespace, max **256** characters). Accepted login name is `AuthService.DevUserName` (`admin` today); not the same as user-record `loginName` — see [faq.md — default credentials](faq.md#where-are-the-default-login-credentials-defined) |
| `password` | `Password` | string | **Required** (non-empty, non-whitespace, max **256** characters). Must match `AuthService.DevPassword`; smoke scripts use `AUTH_PASSWORD` in [`defaults.sh`](../scripts/defaults.sh) |

The Angular app sends `{ userName, password }` from `AccountService.login()`, matching the API contract. See [front-end-models.md](front-end-models.md).

**Example:**

```json
{
  "userName": "admin",
  "password": "123456789"
}
```

### `Claims` — login response

| JSON property | C# property | Type | Notes |
|---------------|-------------|------|-------|
| `userName` | `UserName` | string | Echoes the authenticated username |
| `token` | `Token` | string | JWT signed by `JwtHelper`; 7-day lifetime |

Invalid credentials return `401 Unauthorized` with an empty body (no `Claims` object). Token signing and validation are documented in [api-jwt-authentication.md](api-jwt-authentication.md).

## User DTOs

### `UserResource`

| JSON property | C# property | Type | Create (`POST`) | Update (`PUT`) | Response (`GET`) |
|---------------|-------------|------|-----------------|----------------|------------------|
| `id` | `Id` | int | Omit (server assigns) | Set in URL path; controller overwrites body `id` | Always present |
| `loginName` | `LoginName` | string | **Required** (non-empty, max **450** characters — matches the SQL Server unique index column) for meaningful create | Can change (unique constraint; same max length) | Present |
| `displayName` | `DisplayName` | string | **Required** (non-empty) | Send fields to update | Present |
| `dateOfBirth` | `DateOfBirth` | datetime (ISO 8601) | Send explicitly | Send fields to update | Present |
| `country` | `Country` | string | User-level country (separate from address) | Same | Present |
| `address` | `Address` | `AddressResource` | Optional nested object | Optional nested object | Present when linked |
| `isActive` | `IsActive` | bool | Send explicitly | Send fields to update | Present |
| `salary` | `Salary` | float | Send explicitly | Send fields to update | Present |
| `profilePictureUrl` | `ProfilePictureUrl` | string | Optional | Optional | Present (may be null) |

`loginName` and `displayName` are marked `[Required]`, `[MinLength(1)]`, and `[NotWhiteSpace]` on `UserResource` (same pattern as `Credentials`); `loginName` also has `[MaxLength(450)]` to match the `Users.LoginName` column used for the unique index, and `displayName` has `[MaxLength(500)]` to reject unreasonably large payloads before they reach the database. Missing, empty, whitespace-only, or overly long `loginName` / `displayName` values on `POST` or `PUT` return `400 Bad Request`. `salary` must be zero or greater when included in the body (`[Range(0, double.MaxValue)]`); negative values return `400 Bad Request`. Optional `profilePictureUrl` rejects whitespace-only values and strings longer than 2048 characters (`[NotWhiteSpace]`, `[MaxLength(2048)]`). Optional user-level `country` and nested `address.country` reject whitespace-only values and strings longer than 100 characters (`[NotWhiteSpace]`, `[MaxLength(100)]` via `MaxCountryLength` on `UserResource` and `AddressResource`). Other nested `address` string properties reject whitespace-only values when sent (`[NotWhiteSpace]`; validated via `IValidatableObject` on `UserResource`) and enforce `[MaxLength]` caps before SQL Server: `city` and `state` (100), `postalCode` (20), `streetName` (200), `streetNumber` (50) — see `AddressResource` constants. Other properties still bind to .NET defaults when omitted (`0`, `false`, `null`, `0001-01-01` for dates). See [api-errors.md](api-errors.md) and [improvement-ideas.md](improvement-ideas.md).

**Example create body:**

```json
{
  "loginName": "jdoe",
  "displayName": "Jane Doe",
  "dateOfBirth": "1990-05-15T00:00:00",
  "country": "US",
  "isActive": true,
  "salary": 75000,
  "profilePictureUrl": "https://example.com/avatar.png",
  "address": {
    "city": "Seattle",
    "country": "US",
    "postalCode": "98101",
    "state": "WA",
    "streetName": "Main St",
    "streetNumber": "100"
  }
}
```

### `AddressResource` (nested)

| JSON property | C# property | Type | Create | Update | Response |
|---------------|-------------|------|--------|--------|----------|
| `id` | `Id` | int | Omit on create | Include when updating existing address | Present when saved |
| `city` | `City` | string | — | — | — |
| `country` | `Country` | string | Address country (may differ from user `country`) | — | — |
| `postalCode` | `PostalCode` | string | — | — | — |
| `state` | `State` | string | — | — | — |
| `streetName` | `StreetName` | string | — | — | — |
| `streetNumber` | `StreetNumber` | string | — | — | — |

On create, EF Core inserts the nested `Address` and links it via `Users.AddressId`. See [repository-pattern.md](repository-pattern.md) and [domain-model.md](domain-model.md).

## Endpoint ↔ DTO matrix

| Method | Route | Auth | Request body | Response body |
|--------|-------|------|--------------|---------------|
| `POST` | `/api/v1/auth/login` | No | `Credentials` | `Claims` |
| `GET` | `/api/v1/users` | Yes | — | `UserResource[]` |
| `GET` | `/api/v1/users/{id}` | Yes | — | `UserResource` or `404 Not Found` (see [api-errors.md](api-errors.md)) |
| `POST` | `/api/v1/users` | Yes | `UserResource` | `UserResource` (mapped from the created entity) |
| `PUT` | `/api/v1/users/{id}` | Yes | `UserResource` | Empty `200 OK` body |
| `DELETE` | `/api/v1/users/{id}` | Yes | — | Empty `200 OK` body |

Per-endpoint controller and service flow: [api-users-crud.md](api-users-crud.md).

## Known quirks

### `loginName` vs `userName`

| Field | DTO | Meaning |
|-------|-----|---------|
| `userName` | `Credentials`, `Claims` | Hardcoded **login** username (`admin`) |
| `loginName` | `UserResource` | Unique **user record** identifier in the database |

Creating a user with `loginName: "jdoe"` does not create a login account. See [README — Authentication vs user data](../README.md#authentication-vs-user-data).

### Front-end naming mismatches

The Angular register form still uses legacy tutorial labels in the UI (`username`, `firstName`, `lastName`), but `RegisterComponent.onSubmit()` maps them to `loginName` and `displayName` before posting. The user list/editor sends API field names directly. See [front-end-models.md](front-end-models.md) and [account-service.md](account-service.md).

## Adding or changing a DTO

1. Add or edit a class under `UserManagement.API/Resources/` with `[JsonProperty("camelCaseName")]` on each public property.
2. Update `DomainToResourceMappingProfile` if the shape maps to a domain entity — see [automapper-mapping.md](automapper-mapping.md).
3. Wire the DTO in the relevant controller action under `Controllers/V1/`.
4. Update [api-responses.md](api-responses.md) and [`api-examples.http`](api-examples.http) with example JSON.
5. If the Angular app consumes the endpoint, align [front-end-models.md](front-end-models.md) and `AccountService` payloads.

## Related docs

- [api-jwt-authentication.md](api-jwt-authentication.md) — login flow, token signing, and `[Authorize]`
- [api-users-crud.md](api-users-crud.md) — per-endpoint Users CRUD walkthrough
- [api-responses.md](api-responses.md) — example JSON response bodies
- [api-errors.md](api-errors.md) — error statuses and edge cases
- [domain-model.md](domain-model.md) — entity ↔ DTO ↔ SQL column mapping
- [automapper-mapping.md](automapper-mapping.md) — mapping profile and controller usage
- [front-end-models.md](front-end-models.md) — Angular form fields vs API JSON
- [code-map.md](code-map.md) — where to change endpoints and DTOs
- [faq.md](faq.md) — login field naming, validation edge cases, and duplicate user handling
