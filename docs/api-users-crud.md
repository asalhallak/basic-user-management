# Users API CRUD guide

Per-endpoint walkthrough for `/api/v1/users`: controller actions, service methods, repository calls, and known quirks. For the service layer overview (`AuthService`, `UsersService`), see [api-services.md](api-services.md). For controller conventions and how to add endpoints, see [api-controllers.md](api-controllers.md). For example JSON bodies, see [api-responses.md](api-responses.md). For error edge cases, see [api-errors.md](api-errors.md).

All user routes require a valid JWT (`Authorization: Bearer <token>`). Obtain a token with `POST /api/v1/auth/login` — see [api-jwt-authentication.md](api-jwt-authentication.md).

For short answers on `userName` vs `loginName`, why `GET /api/v1/users` returns `401` without a token or with an invalid Bearer value, what `GET /api/v1/users/{id}` returns for a missing user, why new SQL user rows are not login accounts, duplicate `loginName` conflicts, and validation `400` for whitespace-only strings, see [faq.md — field names](faq.md#what-is-the-difference-between-username-loginname-and-username), [faq.md — 401 without token](faq.md#why-does-get-apiv1users-return-401-without-a-token), [faq.md — invalid Bearer](faq.md#why-does-get-apiv1users-return-401-when-i-send-authorization-bearer), [faq.md — missing user](faq.md#what-does-get-apiv1usersid-return-for-a-missing-user), [faq.md — created user vs login](faq.md#i-created-a-user--why-cant-i-log-in-with-that-account), [faq.md — duplicate `loginName`](faq.md#why-does-creating-a-user-with-a-duplicate-loginname-fail), and [faq.md — whitespace validation](faq.md#why-does-login-or-user-createupdate-return-400-for-whitespace-only-strings).

## Overview

```mermaid
flowchart LR
    Client[HTTP client]
    Ctrl[UsersController]
    Svc[UsersService]
    UoW[IUnitOfWork]
    Repo[UserRepository]
    DB[(SQL Server)]

    Client -->|JWT + JSON| Ctrl
    Ctrl -->|IMapper| Svc
    Svc --> UoW
    UoW --> Repo
    Repo --> DB
```

| Layer | File | Role |
|-------|------|------|
| Controller | `UserManagement.API/Controllers/V1/UsersController.cs` | Routing, `[Authorize]`, AutoMapper at the HTTP boundary |
| Service | `UserManagement.API/Services/UsersService.cs` | Orchestrates repository calls; returns domain `User` entities |
| DTO | `UserManagement.API/Resources/UserResource.cs` | JSON request/response shape (`loginName`, nested `address`, etc.) |
| Repository | `UserManagement.DataAccess.EFCore/Repositories/UserRepository.cs` | EF queries with `Include(u => u.Address)` |

## Endpoint summary

| Method | Route | Controller | Service | Response |
|--------|-------|------------|---------|----------|
| `GET` | `/api/v1/users` | `Get()` | `GetAll()` | `200` — JSON array of `UserResource` |
| `GET` | `/api/v1/users/{id}` | `Get(id)` | `Get(id)` | `200` — `UserResource`; `404` when missing |
| `POST` | `/api/v1/users` | `Add(user)` | `Add(entity)` | `200` — mapped `UserResource` |
| `PUT` | `/api/v1/users/{id}` | `Update(id, user)` | `Update(entity)` | `200` — empty body; `404` when missing |
| `DELETE` | `/api/v1/users/{id}` | `Delete(id)` | `Delete(id)` | `200` — empty body; `404` when missing |

## `GET /users` — list all users

**Flow:**

1. `UsersController.Get()` calls `_usersService.GetAll()`.
2. `UsersService.GetAll()` delegates to `_unitOfWork.Users.GetAllIncludeAddress()`.
3. `UserRepository.GetAllIncludeAddress()` runs `Users.Include(u => u.Address).ToList()`.
4. The controller maps entities to DTOs: `_mapper.Map<List<UserResource>>(...)`.
5. Returns `200 OK` with a JSON array (empty database → `[]`).

**Try it:** `docs/api-examples.http` → `### List users`, or `curl` with a token from [README — Try it with curl](../README.md#try-it-with-curl).

## `GET /users/{id}` — get one user

**Flow:**

1. `UsersController.Get(int id)` calls `_usersService.Get(id)`.
2. `UserRepository.GetIncludeAddress(id)` uses `FirstOrDefault()` — returns `null` when the ID does not exist.
3. When the entity is missing, the controller returns `404 Not Found`.
4. Otherwise AutoMapper maps the entity to `UserResource` and returns `200 OK`.

## `POST /users` — create a user

**Flow:**

1. ASP.NET Core binds the JSON body to `UserResource`.
2. `_mapper.Map<User>(user)` converts the DTO (including nested `address`) to a domain entity.
3. `UsersService.Add` calls `_unitOfWork.Users.Add(user)` then `_unitOfWork.Complete()` to persist.
4. EF Core assigns `id` and `address.id` via identity columns.
5. The controller maps the created entity to `UserResource` and returns `200 OK`.

**Constraints:** `loginName` must be unique at the database level. Duplicates return `409 Conflict` — see [api-errors.md](api-errors.md).

**Required fields:** `loginName` and `displayName` are required on `UserResource`. Missing or empty values return `400 Bad Request`. Other omitted fields may persist default values (`0`, `false`, `null`). See [domain-model.md](domain-model.md) for the full field list.

## `PUT /users/{id}` — update a user

**Flow:**

1. Route `id` is copied onto the DTO: `user.Id = id` before mapping.
2. `_mapper.Map<User>(user)` builds the entity (including nested address when provided).
3. `UsersService.Update` loads the user with `_unitOfWork.Users.GetById(id)`. When the entity is missing, the controller returns `404 Not Found`.
4. Otherwise `_unitOfWork.Users.Update(user)` then `Complete()`.
5. Returns `200 OK` with an empty body.

**Notes:**

- Send the fields you want to change plus any required nested `address` data the form expects.
- Partial updates are not implemented; the Angular editor sends the full form payload.

## `DELETE /users/{id}` — delete a user

**Flow:**

1. `UsersService.Delete(id)` loads the user with `_unitOfWork.Users.GetById(id)`.
2. When the entity is missing, the controller returns `404 Not Found`.
3. Otherwise `_unitOfWork.Users.Remove(user)` then `Complete()`.
4. Returns `200 OK` with an empty body.

**Foreign key:** `Users.AddressId` uses `ON DELETE RESTRICT`. Deleting an address row directly while a user references it will fail; delete through the user endpoint or clear the relationship first.

## Nested address handling

Create and update requests may include an `address` object on `UserResource`. AutoMapper maps `AddressResource` ↔ `Address` in both directions. EF Core persists the address through the user's navigation property and sets `Users.AddressId`.

For column-level mapping, see [domain-model.md](domain-model.md). For repository insert/update details, see [repository-pattern.md](repository-pattern.md).

## Angular client mapping

The Angular app calls these endpoints through `AccountService`:

| UI action | `AccountService` method | API call |
|-----------|-------------------------|----------|
| User list | `getAll()` | `GET /api/v1/users` |
| Add/edit form load | `getById(id)` | `GET /api/v1/users/{id}` |
| Create user | `register(user)` | `POST /api/v1/users` |
| Update user | `update(id, params)` | `PUT /api/v1/users/{id}` |
| Delete from list | `delete(id)` | `DELETE /api/v1/users/{id}` |

Components live under `front-end/src/app/users/`. Form field names align with the API on the add/edit screen; see [front-end-models.md](front-end-models.md).

## Good first improvements

| Task | Start in | Doc |
|------|----------|-----|
| Return `404` for missing user on `DELETE` | `UsersController.Delete(int id)` or `UsersService.Delete` | [api-errors.md](api-errors.md) |
| Return `409` for duplicate `loginName` | ~~`UsersService.Add` or controller~~ | Fixed — see [api-errors.md](api-errors.md) |
| ~~Map POST response to `UserResource`~~ | ~~`UsersController.Add`~~ | Fixed — see [automapper-mapping.md](automapper-mapping.md) |
| ~~Add `[Required]` or FluentValidation~~ | ~~`UserResource`~~ | Partially fixed — `loginName` and `displayName` are required; extend with FluentValidation for remaining fields |

## Related docs

- [api-services.md](api-services.md) — AuthService and UsersService method reference
- [api-responses.md](api-responses.md) — example JSON response bodies
- [api-resources.md](api-resources.md) — DTO classes, JSON properties, and endpoint matrix
- [api-errors.md](api-errors.md) — `401`, `500`, and missing-user edge cases
- [automapper-mapping.md](automapper-mapping.md) — entity ↔ DTO mapping
- [repository-pattern.md](repository-pattern.md) — `IUnitOfWork`, `UserRepository`, and `Complete()`
- [api-request-flow.md](api-request-flow.md) — HTTP middleware and layered request flow
- [code-map.md](code-map.md) — file locations when changing endpoints or persistence
- [domain-model.md](domain-model.md) — entity ↔ API JSON ↔ SQL column mapping
