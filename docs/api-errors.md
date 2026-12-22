# API errors and edge cases

What to expect when requests fail or hit unusual inputs. For successful response shapes, see [api-responses.md](api-responses.md). For request examples, see [api-examples.http](api-examples.http).

For short answers to common auth `401`, session expiry, duplicate `loginName` `409`, and validation `400` cases, see [faq.md — Authentication and users](faq.md#authentication-and-users) and [faq.md — API behavior](faq.md#api-behavior).

This sample API intentionally keeps validation and error handling minimal. The tables below describe **current behavior**, including gaps you may want to fix when extending the project.

## Authentication

| Situation | Status | Body | Notes |
|-----------|--------|------|-------|
| Valid credentials | `200` | `{ userName, token }` | See [api-responses.md](api-responses.md) |
| Missing, empty, or whitespace-only `userName` / `password` | `400` | validation problem details | `[Required]`, `[MinLength(1)]`, and `[NotWhiteSpace]` on `Credentials`; automatic `[ApiController]` validation |
| `userName` or `password` longer than 256 characters | `400` | validation problem details | `[MaxLength(256)]` on `Credentials` (`Credentials.MaxFieldLength`) |
| Wrong username or password | `401` | empty | `AuthService.Login` returns `null`; controller responds with `Unauthorized()` |
| Missing `Authorization` on a protected route | `401` | empty | JWT middleware rejects the request |
| Expired or malformed JWT | `401` | empty | Re-login via `POST /auth/login` |
| Valid JWT on `/users` routes | varies | varies | Protected routes succeed when the token is valid |

## Users — documented vs actual behavior

`GET /users/{id}`, `PUT /users/{id}`, and `DELETE /users/{id}` return `404 Not Found` when the ID does not exist. Dedicated integration tests cover each verb: `GetUserById_NotFound_ReturnsNotFound`, `UpdateUser_NotFound_ReturnsNotFound`, and `DeleteUser_NotFound_ReturnsNotFound` in `ApiIntegrationTests.cs` (the end-to-end CRUD test also asserts get-by-id `404` after delete).

| Situation | Documented | Actual today | Body |
|-----------|------------|--------------|------|
| `GET /users/{id}` — ID exists | `200` | `200` | user object |
| `GET /users/{id}` — ID missing | `404` | `404` | empty |
| `DELETE /users/{id}` — ID missing | `404` | `404` | empty |
| `PUT /users/{id}` — ID missing | `404` | `404` | empty |

## Database constraint violations

`Users.LoginName` has a **unique index** at the database level (`IX_Users_LoginName`).

| Situation | Typical status | What you see |
|-----------|----------------|--------------|
| `POST /users` with a duplicate `loginName` | `409` | `{ "message": "A user with this loginName already exists." }` |
| `PUT /users/{id}` with a `loginName` already used by another user | `409` | Same message as duplicate `POST` |
| `POST /users` with `loginName` / `displayName` null, empty, or whitespace-only | `400` | `[Required]`, `[MinLength(1)]`, and `[NotWhiteSpace]` on `UserResource`; no row is created |
| `POST` or `PUT /users` with `loginName` longer than 450, `displayName` longer than 500, `profilePictureUrl` longer than 2048 characters, or user-level `country` longer than 100 characters | `400` | `[MaxLength]` on `UserResource`; no row is created or updated |
| `POST` or `PUT /users` with nested `address.country` longer than 100 characters | `400` | `[MaxLength]` on `AddressResource`; no row is created or updated |
| `POST` or `PUT /users` with nested `address.city` or `address.state` longer than 100 characters, `postalCode` longer than 20, `streetName` longer than 200, or `streetNumber` longer than 50 | `400` | `[MaxLength]` on `AddressResource`; no row is created or updated |

The controller checks for an existing `loginName` before insert or update via `UsersService.LoginNameExists`.

## Malformed or incomplete JSON

`UserResource` requires `loginName` and `displayName` on `POST /users` and `PUT /users/{id}`. When either is missing, empty, or whitespace-only, ASP.NET Core returns `400 Bad Request` with a validation problem details body (`[Required]`, `[MinLength(1)]`, and `[NotWhiteSpace]`; automatic `[ApiController]` validation).

Other fields still bind to .NET defaults when omitted (`0`, `false`, `null`, `0001-01-01` for dates). `salary` must be **zero or greater** when present in the JSON body (`[Range(0, double.MaxValue)]` on `UserResource`); negative values return `400 Bad Request`. When `country`, `profilePictureUrl`, or any nested `address` string field is present in JSON, it must not be empty or whitespace-only (`[NotWhiteSpace]` on `UserResource` and `AddressResource`; nested `address` is validated via `UserResource` implementing `IValidatableObject`). User-level and nested `address` `country` values longer than 100 characters return `400 Bad Request` (`UserResource.MaxCountryLength` / `AddressResource.MaxCountryLength`). Other nested `address` strings that exceed their `AddressResource` max lengths (`city` / `state` 100, `postalCode` 20, `streetName` 200, `streetNumber` 50) also return `400 Bad Request`.

## Development vs production errors

In **Development**, unhandled exceptions (for example deleting a non-existent user) return the ASP.NET Core developer exception page with a `500` status.

In **non-Development** environments, unhandled exceptions return a generic `500` without detailed stack traces.

## Quick troubleshooting

| Symptom | Likely cause | What to try |
|---------|--------------|-------------|
| `401` on every `/users` call | Missing, expired, or wrong JWT | `make token` or log in again |
| `400 Bad Request` on login | Missing, empty, or whitespace-only `userName` / `password` | Send both fields with non-blank values in the JSON body |
| `500` on `POST /users` | Unexpected server error (not a duplicate `loginName`) | Check API logs; duplicates now return `409` |
| `409 Conflict` on `POST` or `PUT /users` | Duplicate `loginName` | Use a unique `loginName` or update the existing user |
| `400 Bad Request` on `POST` or `PUT /users` | Missing, empty, or whitespace-only `loginName` / `displayName` | Include both fields with non-blank values in the JSON body |
| `404 Not Found` for `GET /users/{id}` | ID does not exist | Confirm the ID with `GET /users` first |
| `404 Not Found` for `DELETE /users/{id}` | ID does not exist | Confirm the ID with `GET /users` first |
| `404 Not Found` for `PUT /users/{id}` | ID does not exist | Confirm the ID with `GET /users` first |

## Related docs

- [faq.md](faq.md) — `userName` vs `loginName`, JWT/session pitfalls, and when `GET /users/{id}` returns `404`
- [api-responses.md](api-responses.md) — success response JSON
- [api-examples.http](api-examples.http) — includes invalid-login, missing-field `400` cases, missing-token examples, and expired JWT `401` cases on all user routes
- [code-map.md](code-map.md) — where to change `UsersController` and `UsersService`
- [README — HTTP status codes](../README.md#http-status-codes)
