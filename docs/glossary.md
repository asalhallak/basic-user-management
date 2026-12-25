# Glossary

Short definitions for terms used across the README, API, Angular app, and scripts. For where to change behavior, see [code-map.md](code-map.md).

For short answers on `userName` vs `loginName`, default dev credentials, login vs user records, health vs `status` vs `verify`, Makefile smoke targets, and fake-backend removal, see [faq.md — field names](faq.md#what-is-the-difference-between-username-loginname-and-username), [faq.md — default credentials](faq.md#where-are-the-default-login-credentials-defined), [faq.md — login vs user record](faq.md#i-created-a-user--why-cant-i-log-in-with-that-account), [faq.md — health vs status vs verify](faq.md#what-is-the-difference-between-make-health-make-status-and-make-verify), [faq.md — setup and tooling](faq.md#setup-and-tooling), and [faq.md — fake backend](faq.md#should-i-remove-the-fake-backend).

## Authentication and security

| Term | Meaning in this project |
|------|-------------------------|
| **JWT** | JSON Web Token returned by `POST /api/v1/auth/login`. Signed with `JwtSecret` in `JwtHelper`; validated by JWT bearer middleware in `Startup.cs`. The Angular app stores it in `localStorage` and sends it as `Authorization: Bearer <token>` on protected routes. See [api-jwt-authentication.md](api-jwt-authentication.md) and [front-end-auth.md](front-end-auth.md). |
| **Bearer token** | HTTP header format the API expects on protected endpoints: `Authorization: Bearer <jwt>`. |
| **Login credentials** | Hardcoded development username/password (`admin` / `123456789`) validated in `AuthService` via `AuthService.DevUserName` and `AuthService.DevPassword`. Smoke scripts mirror the same defaults in `scripts/defaults.sh`. Not stored in the database. See [faq.md](faq.md#where-are-the-default-login-credentials-defined). |
| **User record** | A profile row in SQL Server (`Users` table) managed through CRUD endpoints. Creating a user does **not** create a login account. |
| **Register page** | Angular form that posts to `POST /api/v1/users`. It requires an existing JWT—it is not public sign-up. Logged-out visitors are redirected to login on init. See [front-end-login-register.md](front-end-login-register.md). |
| **Fake backend** | Legacy tutorial HTTP interceptor in `helpers/fake-backend.ts` that simulated API routes in the browser. **Not registered** in `app.module.ts` — the app uses the real ASP.NET Core API. Clear stale `localStorage` if you see tutorial tokens (`fake-jwt-token`). See [fake-backend.md](fake-backend.md). |
| **CORS** | Cross-Origin Resource Sharing — browser security requiring the API to allow requests from the Angular dev server origin (`http://localhost:4200`). Configured in `CorsOriginConfiguration.cs`. See [cors-configuration.md](cors-configuration.md). |
| **AuthGuard** | Angular route guard that redirects unauthenticated visitors to `/account/login` with a `returnUrl` query parameter. Requires `AccountService.isLoggedIn()` to return true (non-empty JWT; expiry is not checked). See [client-server-auth.md](client-server-auth.md), [angular-routing.md](angular-routing.md), [front-end-login-register.md](front-end-login-register.md), and [front-end-interceptors.md](front-end-interceptors.md). |

## API and data model

| Term | Meaning in this project |
|------|-------------------------|
| **`GET /health`** | Anonymous liveness probe at the API root (not under `/api/v1`). Returns plain-text `Healthy` with `Content-Type: text/plain` when the host is up; HTTP `503` with body `Unhealthy` when registered health checks fail. Constants live in `HealthLiveness.cs`; shell scripts read matching `HEALTH_LIVENESS_*` defaults in `scripts/defaults.sh`. Used by `health.sh`, `verify-stack.sh`, `make health`, and `make token`. See [api-responses.md](api-responses.md#health-liveness) and [environment-variables.md](environment-variables.md#shell-script-variables). |
| **`HEALTH_LIVENESS_*`** | Shell variables in `scripts/defaults.sh` (`HEALTH_LIVENESS_HEALTHY_BODY`, `HEALTH_LIVENESS_UNHEALTHY_BODY`, `HEALTH_LIVENESS_CONTENT_TYPE`) that mirror `HealthLiveness` in the API. `check_api_liveness` and `health.sh` assert the `GET /health` contract against these values. Guarded by `HealthLivenessSyncTests`. |
| **`/api/v1`** | Base path for all REST endpoints (version 1). |
| **`userName`** | JSON field on the login request body (`Credentials.cs`). ASP.NET Core binding is case-insensitive, so `username` from the Angular app also works. |
| **`loginName`** | Unique identifier for a user **record** in the database and API (`UserResource`). Not the same as the hardcoded login username. |
| **`displayName`** | Human-readable name shown in the user list and editor. |
| **UserResource** | API DTO in `Resources/UserResource.cs`—the JSON shape returned and accepted by user endpoints. See [api-resources.md](api-resources.md). |
| **NotWhiteSpace** | Custom validation attribute (`Helpers/NotWhiteSpaceAttribute.cs`) paired with `[Required]` and `[MinLength(1)]` on `Credentials` and `UserResource`. Rejects whitespace-only strings (`"   "`, `"\t"`) with `400 Bad Request` before controller logic runs. See [coding-standards.md](coding-standards.md#api-input-validation) and [faq.md](faq.md). |
| **AddressResource** | Nested address object on create/update user requests. See [api-resources.md](api-resources.md). |
| **Entity** | Domain model class in `UserManagement.Domain/Entities/` (e.g. `User`, `Address`). Mapped to database tables by EF Core. See [domain-model.md](domain-model.md) for field mapping. |
| **Migration** | EF Core schema change file under `Migrations/`. Applied with `make migrate` or `dotnet ef database update`. |
| **Unit of work** | `IUnitOfWork` coordinates repositories and saves changes in a single transaction. See [repository-pattern.md](repository-pattern.md). |

## Architecture layers

| Term | Meaning in this project |
|------|-------------------------|
| **UserManagement.API** | ASP.NET Core web project—controllers, services, JWT setup, AutoMapper profiles. |
| **UserManagement.Domain** | Entities and repository interfaces; no database or HTTP dependencies. |
| **UserManagement.DataAccess.EFCore** | EF Core `ApplicationContext`, repository implementations, and migrations. |
| **Controller** | Thin HTTP adapter in `Controllers/V1/` that delegates to a service. `AuthController` handles login; `UsersController` handles all `/api/v1/users` CRUD — see [api-controllers.md](api-controllers.md) and [api-users-crud.md](api-users-crud.md). |
| **Service** | Business logic (`AuthService`, `UsersService`) between controllers and repositories. See [api-services.md](api-services.md). |
| **Repository** | Data-access class implementing a domain interface (e.g. `UserRepository`). See [repository-pattern.md](repository-pattern.md). |
| **AutoMapper** | Maps between domain entities and API resources via `DomainToResourceMappingProfile`. See [automapper-mapping.md](automapper-mapping.md). |

## Front end

| Term | Meaning in this project |
|------|-------------------------|
| **`apiUrl`** | Base URL in `environment.ts` (default `http://localhost:5000`). All HTTP calls prepend this value. |
| **Interceptor** | Angular `HTTP_INTERCEPTORS` chain: `JwtInterceptor` attaches the stored JWT to `environment.apiUrl` requests; `ErrorInterceptor` auto-logouts on `401`/`403` and re-throws error messages. See [front-end-interceptors.md](front-end-interceptors.md). |
| **AlertService** | Pub/sub service for Bootstrap alert banners (`success`, `error`, etc.). Rendered by `<alert>` in `app.component.html`. See [front-end-alerts.md](front-end-alerts.md). |
| **`AccountService`** | Angular singleton that calls auth and user CRUD endpoints, stores the JWT in `localStorage`, and exposes the current session. See [account-service.md](account-service.md). |
| **`isLoggedIn()`** | `AccountService` helper that returns true when the stored session includes a non-empty JWT string. Shared by `AuthGuard`, `JwtInterceptor`, `ErrorInterceptor`, `AppComponent`, `LoginComponent`, and `RegisterComponent`. Does not check JWT expiry — see [faq.md](faq.md). |
| **`extractHttpErrorMessage()`** | Pure helper in `helpers/error-message.util.ts` that maps ASP.NET Core error bodies to a user-facing string for toast display. Called by `ErrorInterceptor` before re-throwing errors to form handlers. See [front-end-interceptors.md](front-end-interceptors.md). |
| **Users module** | Lazy-loaded Angular module at `/users` with list, add, and edit screens. See [front-end-users.md](front-end-users.md). |
| **Auth module** | Lazy-loaded Angular module at `/account` with login and register forms. See [front-end-login-register.md](front-end-login-register.md). |
| **NgModule** | Angular module boundary (`AppModule`, `AuthModule`, `UsersModule`). Root module registers interceptors; feature modules lazy-load on first navigation. See [front-end-modules.md](front-end-modules.md). |
| **App shell** | Root `AppComponent` layout: navbar (when logged in), global `<alert>`, and top-level `router-outlet`. See [front-end-shell.md](front-end-shell.md). |
| **`localStorage`** | Browser storage where `AccountService` persists the logged-in user object (including the token). |
| **SPA** | Single-page application—the Angular app served at `http://localhost:4200` during development. |

## Local development

| Term | Meaning in this project |
|------|-------------------------|
| **`make check-deps`** | Verify Docker (Compose V2), .NET SDK, Node.js, npm, and curl are on `PATH` via `scripts/check-deps.sh`. Fails when a required tool is missing; warns on optional `dotnet-ef` or version skew. See [faq.md](faq.md#when-should-i-run-make-check-deps). |
| **`make ci`** | Compile and unit-test check matching GitHub Actions. Does not start Docker or dev servers. See [faq.md](faq.md#when-should-i-run-make-ci). |
| **`make install`** | Install dependencies after clone or lockfile changes: `npm install` in `front-end/`, `dotnet restore` in `UserManagementAPI/`, and **`install-ef`** for the global `dotnet-ef` tool. Not part of `make build` or `make ci`. See [faq.md](faq.md#when-should-i-run-make-install). |
| **`make install-ef`** | Install the global `dotnet-ef` CLI when missing (idempotent). Required for `make migrate`; included in `make install`. See [faq.md](faq.md#when-should-i-run-make-install-ef). |
| **`make build`** | Compile the API and front-end production bundle using existing `node_modules` (no `npm ci`, no unit tests). Runs `build-api` then `build-frontend`. Faster for day-to-day iteration; run **`make ci`** before opening a PR to match GitHub Actions. See [faq.md](faq.md#when-should-i-run-make-build) and [ci-and-builds.md — CI vs local build differences](ci-and-builds.md#ci-vs-local-build-differences). |
| **`make build-api`** | .NET solution compile only. Pair with **`make test-api`** after API changes. See [faq.md](faq.md#when-should-i-run-make-build-api-or-make-build-frontend). |
| **`make build-frontend`** | Production Angular build to `front-end/dist/` via `npm-front-end.sh` (sets `NODE_OPTIONS` on Node 17+). Pair with **`make test-frontend`** or **`make lint-frontend`**. See [faq.md](faq.md#when-should-i-run-make-build-api-or-make-build-frontend). |
| **CI concurrency** | GitHub Actions setting in [`.github/workflows/ci.yml`](../.github/workflows/ci.yml) (`cancel-in-progress: true` per ref). Rapid pushes to a PR or `main` cancel superseded runs so only the latest commit is built. A **cancelled** workflow is expected during iteration, not a failed test. See [ci-and-builds.md — Workflow concurrency](ci-and-builds.md#workflow-concurrency) and [faq.md](faq.md#why-did-github-actions-cancel-my-ci-run). |
| **`make test`** | Run all unit tests (`test-api` then `test-frontend`). Faster than `make ci` when you only need tests after a build. See [faq.md](faq.md#when-should-i-run-make-test). |
| **`make test-api`** | .NET xUnit only (same suite as CI, including documentation sync guards). Run after `make build-api`. See [faq.md](faq.md#when-should-i-run-make-test-api). |
| **`make test-frontend`** | Headless Karma once via `scripts/npm-front-end.sh test`. Run after `make build-frontend`. See [faq.md](faq.md#when-should-i-run-make-test-frontend). |
| **`make lint-frontend`** | Run TSLint via `scripts/npm-front-end.sh run lint` (not part of CI; sets `NODE_OPTIONS` on Node 17+ like other Makefile Angular targets). See [faq.md](faq.md#when-should-i-run-make-lint-frontend). |
| **`make clean`** | Delete .NET `bin`/`obj` folders and `front-end/dist`. Use before `make ci` when you want a compile from scratch. Same as the **clean** VS Code task. See [faq.md](faq.md#when-should-i-run-make-clean) and [vscode-setup.md](vscode-setup.md). |
| **`make verify`** | Full runtime smoke test via `scripts/verify-stack.sh` (37 ordered checks): database up, API liveness (`GET /health`), JWT guard on list/get-by-id and mutating `/users` routes, login validation, authenticated `GET /users`, `GET /users/99999` → `404` for a missing id, and Angular dev server reachability (skipped when `SKIP_FRONTEND=1`). Fails on the first check that does not pass. See [faq.md](faq.md#when-should-i-run-make-verify). Step list: [scripts.md — verify-stack.sh](scripts.md#verify-stacksh). |
| **`make verify-api`** | Same as `make verify` with `SKIP_FRONTEND=1` — skips the Angular dev server probe. Use when you are changing API, auth, or scripts only and are not running `make run-frontend`. Equivalent to `SKIP_FRONTEND=1 make verify`. See [faq.md](faq.md#when-should-i-run-make-verify-api). |
| **`make run-api`** | Foreground `dotnet run` for the API on `http://localhost:5000`. Requires SQL Server for user routes; does not start Docker or the Angular dev server. See [faq.md](faq.md#when-should-i-run-make-run-api). |
| **`make run-frontend`** | Foreground Angular dev server on `http://localhost:4200` via `npm-front-end.sh` (sets `NODE_OPTIONS` on Node 17+). Needs a reachable API for authenticated UI flows. See [faq.md](faq.md#when-should-i-run-make-run-frontend). |
| **`make status`** | Informational report of what appears to be running (`scripts/status.sh`). HTTP probes use `curl --connect-timeout 2 --max-time 10`, so unreachable API or front-end URLs may take up to about 10 seconds each. Never fails (exit `0`). See [faq.md](faq.md#when-should-i-run-make-status) and [faq.md — slow probes](faq.md#why-can-make-status-take-several-seconds-when-a-service-is-stopped). |
| **`make setup`** | First-time database bootstrap: `make db-up` then `make migrate`. Same end state as `make db-reset` except `db-reset` wipes the volume first. See [faq.md](faq.md#when-should-i-run-make-setup) and [faq.md — setup vs db-up vs migrate](faq.md#what-is-the-difference-between-make-setup-make-db-up-and-make-migrate). |
| **`make db-up`** | Start the SQL Server container (`docker compose up -d`). Does not remove existing data in the Docker volume. See [faq.md](faq.md#when-should-i-run-make-db-up). |
| **`make db-down`** | Stop containers with `docker compose down` (volume preserved). Same as the **db-down** VS Code task. See [faq.md](faq.md#when-should-i-run-make-db-down). |
| **`make db-logs`** | Follow SQL Server container logs (`docker compose logs -f db`) until **Ctrl+C**. Useful when `make migrate` fails or the `db` service is slow to become healthy. See [faq.md](faq.md#when-should-i-run-make-db-logs). |
| **`make db-reset`** | `docker compose down -v` then `make setup` — deletes the database volume and re-applies migrations. See [faq.md](faq.md#when-should-i-run-make-db-reset) and [database.md](database.md#reset-the-database). |
| **`make migrate`** | Runs `wait-for-db.sh`, then applies EF Core migrations. The Makefile retries `dotnet ef database update` up to **three** times with **5 s** between failures after the container is healthy. See [faq.md](faq.md#when-should-i-run-make-migrate), [database.md](database.md#migrations), and [scripts.md — wait-for-db.sh](scripts.md#wait-for-dbsh). |
| **`make health`** | Calls `GET /health` on the running API via `scripts/health.sh`; fails with non-zero exit unless HTTP `200`, plain-text `Content-Type`, and body exactly `Healthy`. See [faq.md](faq.md#when-should-i-run-make-health). |
| **`make token`** | Runs `scripts/get-token.sh`: `GET /health` liveness check, then `POST /api/v1/auth/login` to print a JWT to stdout. See [faq.md](faq.md#when-should-i-run-make-token). |
| **`make help`** | List every Makefile target and its short `##` description (same output as the **help** VS Code task). See [faq.md](faq.md#when-should-i-run-make-help). |
| **Makefile shortcuts (README)** | Table in [README.md — Makefile shortcuts](../README.md#makefile-shortcuts) with a row for each `##`-documented Makefile target. `MakefileSyncTests` fails CI when a target is missing from that table. |
| **SA password** | SQL Server system administrator password in `docker-compose.yml`. Must match the API connection string. |
| **Host port 1434** | SQL Server port on your machine (mapped from container port 1433). |
| **VS Code tasks** | Makefile-backed commands in [`.vscode/tasks.json`](../.vscode/tasks.json), listed in [vscode-setup.md](vscode-setup.md). Adding or renaming a task label requires updating the task table there; `VsCodeTasksSyncTests` fails CI on drift. |

## Related docs

- [solution-structure.md](solution-structure.md) — .NET solution layout, namespaces, and Angular folders
- [faq.md](faq.md) — [field names](faq.md#what-is-the-difference-between-username-loginname-and-username), [login vs user records](faq.md#i-created-a-user--why-cant-i-log-in-with-that-account), Makefile targets, and smoke-test pitfalls
- [improvement-ideas.md](improvement-ideas.md) — known gaps and good first contribution tasks
- [code-map.md](code-map.md) — where to change endpoints, auth, schema, and UI
- [api-jwt-authentication.md](api-jwt-authentication.md) — API login, token signing, and bearer validation
- [front-end-interceptors.md](front-end-interceptors.md) — JwtInterceptor, ErrorInterceptor, and request chain order
- [front-end-auth.md](front-end-auth.md) — JWT flow in the Angular app
- [front-end-shell.md](front-end-shell.md) — AppComponent navbar and home page layout
- [api-responses.md](api-responses.md) — example JSON response bodies
- [environment-variables.md](environment-variables.md) — configuration reference
