# API response reference

Example response bodies for the public **health** endpoint and `/api/v1` routes. For request shapes and curl examples, see the [README API reference](../README.md#api-reference) and [`api-examples.http`](api-examples.http).

For short answers on `GET /health` vs `make status` / `make verify`, dev login response fields, and common `401` / `404` / `409` outcomes, see [faq.md — health vs status vs verify](faq.md#what-is-the-difference-between-make-health-make-status-and-make-verify), [faq.md — Authentication and users](faq.md#authentication-and-users), and [faq.md — API behavior](faq.md#api-behavior).

All successful user payloads use **camelCase** property names (for example `loginName`, `displayName`).

## Health (liveness)

`GET /health` is mapped outside the versioned API prefix. It does not require authentication and does not touch the database — use it to confirm the ASP.NET Core host is listening (`make health`, `scripts/health.sh`, `make verify`, `make status`, README verify table).

### `GET /health` — success (`200`)

Plain-text body (`Startup` maps `/health` with an explicit `text/plain` writer; canonical strings live in `HealthLiveness` in `UserManagement.API/Helpers/HealthLiveness.cs`):

```
Healthy
```

`Content-Type` is `text/plain`. Local smoke helpers (`make health`, `scripts/health.sh`, `check_api_liveness` in `scripts/defaults.sh`) require this exact contract — not just HTTP `200`.

### `GET /health` — degraded (`503`)

When any registered health check reports a non-healthy status, the same endpoint returns **503 Service Unavailable** with a plain-text body:

```
Unhealthy
```

This sample registers only the default ASP.NET Core health checks (host process liveness), so you normally see `200` / `Healthy` during local development. The `503` path exists so monitors and scripts can distinguish “host up but failing checks” from a successful liveness probe once you add checks that depend on SQL Server or other dependencies.

## Authentication

### `POST /auth/login` — success (`200`)

```json
{
  "userName": "admin",
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
}
```

The `token` value is a JWT. Send it on protected routes as `Authorization: Bearer <token>`.

### `POST /auth/login` — invalid credentials (`401`)

Empty body. The API returns `401 Unauthorized` when the username or password does not match the hardcoded development credentials.

### `POST /auth/login` — validation failure (`400`)

When `userName` or `password` is missing, empty, or whitespace-only, `[ApiController]` model validation runs before `AuthService.Login`. The response is `400 Bad Request` with ASP.NET Core **validation problem details** JSON (`application/problem+json`).

Example (empty `userName` after binding):

```json
{
  "errors": {
    "UserName": [
      "The UserName field is required."
    ]
  },
  "title": "One or more validation errors occurred.",
  "status": 400,
  "traceId": "00-..."
}
```

Whitespace-only values use the custom `[NotWhiteSpace]` message instead:

```json
{
  "errors": {
    "Password": [
      "The Password field cannot be empty or whitespace."
    ]
  },
  "title": "One or more validation errors occurred.",
  "status": 400,
  "traceId": "00-..."
}
```

Property names in `errors` are **PascalCase** (`UserName`, `Password`) because they follow C# model property names, even though the JSON request uses camelCase (`userName`, `password`). Reproduce cases in [`api-examples.http`](api-examples.http). See [api-errors.md](api-errors.md#authentication) and [coding-standards.md](coding-standards.md#api-input-validation).

## Users

Protected routes require `Authorization: Bearer <token>`. Without a valid token, responses are `401 Unauthorized` with an empty body. For per-endpoint controller and service flow, see [api-users-crud.md](api-users-crud.md).

### `GET /users` — success (`200`)

Returns a JSON array. An empty database yields `[]`.

```json
[
  {
    "id": 1,
    "loginName": "jdoe",
    "displayName": "Jane Doe",
    "dateOfBirth": "1990-05-15T00:00:00",
    "country": "US",
    "isActive": true,
    "salary": 75000,
    "profilePictureUrl": "https://example.com/avatar.png",
    "address": {
      "id": 1,
      "city": "Seattle",
      "country": "US",
      "postalCode": "98101",
      "state": "WA",
      "streetName": "Main St",
      "streetNumber": "100"
    }
  }
]
```

### `GET /users/{id}` — success (`200`)

Returns a single user object with the same shape as one element from the list above.

### `GET /users/{id}` — not found

`404` with an empty body when the ID does not exist.

### `POST /users` — validation failure (`400`)

Same validation problem details shape as login. Typical triggers:

| Input | Validation |
|-------|------------|
| Missing, empty, or whitespace-only `loginName` / `displayName` | `[Required]`, `[MinLength(1)]`, `[NotWhiteSpace]` on `UserResource` |
| `loginName` longer than 450 characters | `[MaxLength(450)]` (matches SQL Server column and unique index) |
| `displayName` longer than 500 characters | `[MaxLength(500)]` |
| `profilePictureUrl` longer than 2048 characters | `[MaxLength(2048)]` |
| User-level `country` or nested `address.country` longer than 100 characters | `[MaxLength(100)]` (`UserResource.MaxCountryLength` / `AddressResource.MaxCountryLength`) |
| Negative `salary` when sent | `[Range(0, double.MaxValue)]` |

```json
{
  "errors": {
    "LoginName": [
      "The LoginName field cannot be empty or whitespace."
    ]
  },
  "title": "One or more validation errors occurred.",
  "status": 400,
  "traceId": "00-..."
}
```

`PUT /users/{id}` uses the same rules on the request body. See [api-errors.md](api-errors.md#users--documented-vs-actual-behavior).

### `POST /users` — duplicate `loginName` (`409`)

```json
{
  "message": "A user with this loginName already exists."
}
```

`PUT /users/{id}` returns the same body when the new `loginName` is already taken by another user.

### `POST /users` — success (`200`)

Returns the created user as a mapped `UserResource` with server-assigned `id` (and `address.id` when an address was included). Property names match the request body plus generated IDs.

```json
{
  "id": 2,
  "loginName": "jdoe",
  "displayName": "Jane Doe",
  "dateOfBirth": "1990-05-15T00:00:00",
  "country": "US",
  "isActive": true,
  "salary": 75000,
  "profilePictureUrl": "https://example.com/avatar.png",
  "address": {
    "id": 2,
    "city": "Seattle",
    "country": "US",
    "postalCode": "98101",
    "state": "WA",
    "streetName": "Main St",
    "streetNumber": "100"
  }
}
```

### `PUT /users/{id}` — not found

`404` with an empty body when the ID does not exist (same as `GET /users/{id}`).

### `PUT /users/{id}` — success (`200`)

Empty body. The update is applied in place; fetch the user with `GET /users/{id}` to read the current state.

### `DELETE /users/{id}` — success (`200`)

Empty body.

### `DELETE /users/{id}` — not found

`404` with an empty body when the ID does not exist.

## Quick reference

| Endpoint | Status | Response body |
|----------|--------|---------------|
| `POST /auth/login` | `200` | `{ userName, token }` |
| `POST /auth/login` | `400` | validation problem details (`errors` keyed by PascalCase property names) |
| `POST /auth/login` | `401` | empty |
| `GET /users` | `200` | array of user objects |
| `GET /users/{id}` | `200` | single user object |
| `GET /users/{id}` | `404` | empty |
| `POST /users` | `200` | created user object |
| `POST /users` | `400` | validation problem details |
| `POST /users` | `409` | `{ "message": "A user with this loginName already exists." }` |
| `PUT /users/{id}` | `200` | empty |
| `PUT /users/{id}` | `400` | validation problem details |
| `PUT /users/{id}` | `404` | empty |
| `PUT /users/{id}` | `409` | duplicate `loginName` message (same as `POST`) |
| `DELETE /users/{id}` | `200` | empty |
| `DELETE /users/{id}` | `404` | empty |
| Any protected route | `401` | empty (missing, expired, or invalid JWT) |

## Related docs

- [faq.md](faq.md) — `make health` / `make verify` expectations, auth vs user records, and status-code pitfalls
- [README — API reference](../README.md#api-reference) — endpoints, request models, and status codes
- [api-errors.md](api-errors.md) — error statuses and edge cases
- [api-examples.http](api-examples.http) — send requests with REST Client
- [code-map.md](code-map.md) — where to change controllers, services, and DTOs
