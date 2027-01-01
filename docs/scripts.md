# Shell scripts reference

Helper scripts under `scripts/` wrap common local development tasks. Each script supports `--help` (or `-h`). Most have a matching Makefile target — run `make help` for the full list.

For short answers on `make health` vs `make status` vs `make verify`, when to run `make status` or `make verify`, slow probes when a service is stopped, and why `make token` or `get-token.sh` fails, see [faq.md — health, status, and verify](faq.md#what-is-the-difference-between-make-health-make-status-and-make-verify), [faq.md — when to run `make status`](faq.md#when-should-i-run-make-status), [faq.md — when to run `make verify`](faq.md#when-should-i-run-make-verify), [faq.md — slow `make status`](faq.md#why-can-make-status-take-several-seconds-when-a-service-is-stopped), and [faq.md — token failures](faq.md#why-does-make-token-or-get-tokensh-fail).

Smoke and status scripts (`health.sh`, `status.sh`, `get-token.sh`, `verify-stack.sh`) load shared defaults from [`defaults.sh`](../scripts/defaults.sh). That file defines `HEALTH_LIVENESS_HEALTHY_BODY`, `HEALTH_LIVENESS_UNHEALTHY_BODY`, and `HEALTH_LIVENESS_CONTENT_TYPE` (aligned with `HealthLiveness` in the API and guarded by `HealthLivenessSyncTests`), `db_container_health` (used by `status.sh`, `verify-stack.sh`, and `wait-for-db.sh`), and `check_api_liveness` (used by `health.sh`, `get-token.sh`, `status.sh`, and `verify-stack.sh` for the plain-text `Healthy` contract). `check_api_liveness` uses `curl --connect-timeout 2 --max-time 10` so a stopped API fails in a few seconds instead of hanging on the default TCP timeout. It also normalizes `API_URL` and `FRONTEND_URL` by removing trailing slashes before building request URLs. URL and login defaults mirror `AuthService` and the README configuration tables so shell helpers stay aligned when defaults change.

## At a glance

| Script | Makefile target | Purpose | Exit code |
|--------|-----------------|---------|-----------|
| [`check-deps.sh`](../scripts/check-deps.sh) | `make check-deps` | Verify Docker, .NET, Node.js, npm, and curl are on PATH | `0` when all required tools are present; `1` if any are missing |
| [`status.sh`](../scripts/status.sh) | `make status` | Report whether the database container, API, and front end appear to be running | Always `0` (informational) |
| [`health.sh`](../scripts/health.sh) | `make health` | Call `GET /health` and print the liveness response body | `0` with body `Healthy` on stdout; `1` if the API is unreachable, status is not `200`, `Content-Type` is not `text/plain`, or body is not `Healthy` |
| [`get-token.sh`](../scripts/get-token.sh) | `make token` | `GET /health`, then print a JWT from `POST /api/v1/auth/login` | `0` with token on stdout; `1` if liveness fails, the API is unreachable, or login fails |
| [`verify-stack.sh`](../scripts/verify-stack.sh) | `make verify`, `make verify-api` | Smoke-check database, JWT protection, login, authenticated users, and optionally the front end | `0` when all checks pass; `1` on the first failure |
| [`wait-for-db.sh`](../scripts/wait-for-db.sh) | `make migrate` (first step) | Poll until the SQL Server container is healthy and ready for connections | `0` when ready; `1` if stopped, unhealthy, or timed out |
| [`npm-front-end.sh`](../scripts/npm-front-end.sh) | `make build-frontend`, `make run-frontend`, `make test-frontend`, `make lint-frontend`, `make ci` (front-end npm steps) | Run npm in `front-end/`; sets `NODE_OPTIONS=--openssl-legacy-provider` on Node 17+ when `.nvmrc` recommends Node 16 | Same as the wrapped `npm` subcommand |

Environment variable overrides (`API_URL`, `AUTH_USER`, `AUTH_PASSWORD`, `FRONTEND_URL`, `SKIP_FRONTEND`) are documented in [environment-variables.md](environment-variables.md).

## When to use which script

```mermaid
flowchart TD
    start([Starting local work]) --> checkDeps[check-deps.sh]
    checkDeps --> setup[make setup + run services]
    setup --> status{Need a quick status?}
    status -->|yes| statusScript[status.sh]
    status -->|no| goal{What do you need?}
    goal -->|Liveness only| healthScript[health.sh]
    goal -->|JWT for curl or REST Client| token[get-token.sh]
    goal -->|Confirm stack before a PR| verify[verify-stack.sh]
    statusScript --> goal
```

| Situation | Use |
|-----------|-----|
| First clone or new machine | `./scripts/check-deps.sh` then `make install` |
| Wondering if services are up | `./scripts/status.sh` — never fails; use before starting long smoke checks |
| Quick API liveness (no login) | `./scripts/health.sh` or `make health` |
| Need a JWT for manual API calls | `./scripts/get-token.sh` or `TOKEN=$(make token)` |
| Pre-PR or after auth/API changes | `./scripts/verify-stack.sh` — fails fast when something is wrong |
| API-only work (no Angular dev server) | `SKIP_FRONTEND=1 ./scripts/verify-stack.sh` or `make verify-api` |

`status.sh` and `verify-stack.sh` overlap on API and front-end probes, but they serve different goals: **status** is a non-blocking snapshot; **verify** runs authenticated checks and exits non-zero on failure.

## check-deps.sh

Verifies prerequisites listed in the [README](../README.md#prerequisites). Warns when the active **.NET SDK** is below **3.1** (this solution targets ASP.NET Core 3.1). Warns when Node.js is not the major version in [`.nvmrc`](../.nvmrc) (currently **16**; Node 17+ can break Angular 11 builds). Also reports whether the optional `dotnet-ef` global tool is installed (warns if missing; run `make install-ef`).

```bash
./scripts/check-deps.sh
./scripts/check-deps.sh --help
make check-deps   # equivalent
```

**Required tools:** Docker with the **Compose V2** plugin (`docker compose`; the standalone `docker-compose` binary is not enough), .NET SDK, Node.js, npm, curl.

**.NET SDK version:** The script prints a warning (not a failure) when `dotnet --version` parses to something below `3.1`. Install a supported SDK before `dotnet build` or `make run-api`.

**Node.js version:** The script reads the recommended major version from `.nvmrc` and prints a warning (not a failure) when the active Node major differs. Use `nvm use` or install that version before running `npm run build` locally. Makefile front-end targets (`build-frontend`, `run-frontend`, `test-frontend`, `lint-frontend`, and the Angular steps in `make ci`) call [`npm-front-end.sh`](#npm-front-endsh) so Node 17+ builds still work without manually exporting `NODE_OPTIONS`.

## npm-front-end.sh

Wraps `npm` in `front-end/`. When the active Node.js major version differs from [`.nvmrc`](../.nvmrc) and `NODE_OPTIONS` is unset, the script exports `NODE_OPTIONS=--openssl-legacy-provider` before running npm (Angular 11 / Webpack on Node 17+).

```bash
./scripts/npm-front-end.sh run build
./scripts/npm-front-end.sh run lint
./scripts/npm-front-end.sh --help
make build-frontend   # equivalent to npm-front-end.sh run build
make lint-frontend  # equivalent to npm-front-end.sh run lint
```

Respects an existing `NODE_OPTIONS` value (the script does not overwrite it).

## status.sh

Prints whether the SQL Server container, API, and Angular dev server respond. HTTP probes use `curl --connect-timeout 2 --max-time 10` (same bounds as `check_api_liveness` and `get-token.sh`) so a hung service does not block the report. When `docker-compose.yml` defines a health check, the database line includes **healthy**, **starting**, or **unhealthy** from `docker compose ps`. Does not log in or validate JWT behavior.

```bash
./scripts/status.sh
./scripts/status.sh --help
make status

# Custom ports
API_URL=http://localhost:5050 FRONTEND_URL=http://localhost:4300 ./scripts/status.sh
```

When the API or front end is not running, each HTTP probe can take up to about 10 seconds before reporting **not reachable** — see [faq.md — Why can make status take several seconds when a service is stopped?](faq.md#why-can-make-status-take-several-seconds-when-a-service-is-stopped).

**API interpretation:** When `check_api_liveness` succeeds, the API line reports **up** with the full `GET /health` contract (HTTP `200`, `Content-Type: text/plain`, body exactly `Healthy`) — the same check as `make health`. If `/health` returns `200` but the body or content type is wrong, status reports that the host is reachable but not healthy. Otherwise HTTP `401` on `GET /api/v1/users` without a token is treated as "up" (JWT protection is active). HTTP `000` means the API is not reachable.

When something is stopped or unreachable, start the relevant services (`make db-up`, `make run-api`, `make run-frontend`). Run `make health` for a quick API liveness probe, then `make verify` for a full stack check or `make verify-api` when you are not running the Angular dev server.

## health.sh

Calls `GET /health` on the running API and prints the plain-text liveness body when the response is HTTP `200`, `Content-Type` is `text/plain`, and the body is exactly `Healthy` (same assertions as step 2 of `verify-stack.sh` and `Health_ReturnsOkWithoutAuthentication` in `ApiIntegrationTests`). Exits non-zero when the host is unreachable, the status is not `200`, the content type differs, or the body differs. When the API returns HTTP `503` with body `Unhealthy`, `check_api_liveness` in `defaults.sh` prints a specific hint to stderr before exiting `1` (see [api-responses.md — Health](api-responses.md#health-liveness)). Use this for a minimal API probe before `make token` or `make verify`.

```bash
./scripts/health.sh
./scripts/health.sh --help
make health

# Custom API base URL
API_URL=http://localhost:5050 ./scripts/health.sh

# Override liveness expectations (must stay aligned with HealthLiveness.cs — see environment-variables.md)
HEALTH_LIVENESS_HEALTHY_BODY=Healthy HEALTH_LIVENESS_CONTENT_TYPE=text/plain ./scripts/health.sh
```

`HEALTH_LIVENESS_UNHEALTHY_BODY` is not asserted on success; `check_api_liveness` uses it to recognize HTTP `503` responses and print a clear failure hint. All three variables are defined in [`defaults.sh`](../scripts/defaults.sh) and documented in [environment-variables.md — Shell script variables](environment-variables.md#shell-script-variables).

## get-token.sh

Calls `GET /health` before `POST /api/v1/auth/login`, then prints the JWT to stdout (suitable for shell capture). The liveness preflight uses the shared `check_api_liveness` helper in `defaults.sh` (HTTP `200`, `Content-Type: text/plain`, body exactly `Healthy`) — the same contract as `health.sh` and step 2 of `verify-stack.sh` — so a stopped API fails fast with a clear message instead of a generic login error. The login `POST` uses `curl --connect-timeout 2 --max-time 10` so a hung API does not block shell scripts indefinitely. On HTTP `401`, the script prints a hint about case-sensitive dev credentials and `AUTH_USER` / `AUTH_PASSWORD`. Requires the API to be running.

```bash
TOKEN=$(./scripts/get-token.sh)
curl -s http://localhost:5000/api/v1/users -H "Authorization: Bearer $TOKEN"

# Inline usage and environment variables
./scripts/get-token.sh --help

# Makefile shortcut
TOKEN=$(make token)
```

When login fails, see [faq.md — Why does make token or get-token.sh fail?](faq.md#why-does-make-token-or-get-tokensh-fail).

Default credentials match the [default login](../README.md#default-login): `admin` / `123456789`. Override with `AUTH_USER` and `AUTH_PASSWORD` when testing different accounts.

## wait-for-db.sh

Polls `docker compose` until the `db` service reports **healthy** (see `docker-compose.yml` health check) or **running** when no health check is defined. Used by `make migrate` before `dotnet ef database update` so migrations do not fail repeatedly while SQL Server is still starting.

```bash
make db-up
./scripts/wait-for-db.sh
./scripts/wait-for-db.sh --help
make migrate   # runs wait-for-db.sh, then applies migrations
```

Override polling with `WAIT_FOR_DB_ATTEMPTS` (default `24`) and `WAIT_FOR_DB_INTERVAL` (default `5` seconds). With the defaults, the script sleeps at most **115 seconds** between polls (`(24 - 1) × 5`). On slow hosts, increase both values — see [environment-variables.md](environment-variables.md#shell-script-variables) and [faq.md — make migrate connection errors](faq.md#why-does-make-migrate-fail-with-a-connection-error-right-after-docker-compose-up).

After `wait-for-db.sh` succeeds, **`make migrate`** (defined in the root `Makefile`, not a separate script) runs `dotnet ef database update` with up to **three** attempts. Each failed attempt prints a retry message and waits **5 seconds** before the next try. That second phase covers brief connection blips after Docker reports **healthy** but before EF Core can open the database.

## verify-stack.sh

Runs an ordered smoke test:

1. SQL Server container is running and **healthy** when a compose health check is defined (`docker compose`; fails while status is **starting** or **unhealthy**)
2. `GET /health` returns `200` with plain-text body `Healthy` (anonymous liveness; matches `Health_ReturnsOkWithoutAuthentication` in `ApiIntegrationTests`)
3. `GET /api/v1/users` returns `401` without a token
4. `GET /api/v1/users/1` returns `401` without a JWT (matches `GetUserById_WithoutToken_ReturnsUnauthorized` in `ApiIntegrationTests`)
5. `GET /api/v1/users/1` returns `401` with an invalid `Authorization: Bearer` value (matches `GetUserById_WithInvalidBearerToken_ReturnsUnauthorized` in `ApiIntegrationTests`)
6. `GET /api/v1/users/1` returns `401` with an empty `Authorization: Bearer` credential (matches `GetUserById_WithEmptyBearerToken_ReturnsUnauthorized` in `ApiIntegrationTests`)
7. `GET /api/v1/users/1` returns `401` with a whitespace-only `Authorization: Bearer` credential (matches `GetUserById_WithWhitespaceOnlyBearerToken_ReturnsUnauthorized` in `ApiIntegrationTests`)
8. `GET /api/v1/users/1` returns `401` with a `Basic` authorization scheme (matches `GetUserById_WithBasicAuthorizationScheme_ReturnsUnauthorized` in `ApiIntegrationTests`)
9. `GET /api/v1/users` returns `401` with an invalid `Authorization: Bearer` value (matches `GetUsers_WithInvalidBearerToken_ReturnsUnauthorized` in `ApiIntegrationTests`)
10. `GET /api/v1/users` returns `401` with an empty `Authorization: Bearer` credential (matches `GetUsers_WithEmptyBearerToken_ReturnsUnauthorized` in `ApiIntegrationTests`)
11. `GET /api/v1/users` returns `401` with a whitespace-only `Authorization: Bearer` credential (matches `GetUsers_WithWhitespaceOnlyBearerToken_ReturnsUnauthorized` in `ApiIntegrationTests`)
12. `GET /api/v1/users` returns `401` with a `Basic` authorization scheme (matches `GetUsers_WithBasicAuthorizationScheme_ReturnsUnauthorized` in `ApiIntegrationTests`)
13. `POST /api/v1/users` returns `401` without a JWT (matches `CreateUser_WithoutToken_ReturnsUnauthorized` in `ApiIntegrationTests`)
14. `PUT /api/v1/users/1` returns `401` without a JWT (matches `UpdateUser_WithoutToken_ReturnsUnauthorized` in `ApiIntegrationTests`)
15. `DELETE /api/v1/users/1` returns `401` without a JWT (matches `DeleteUser_WithoutToken_ReturnsUnauthorized` in `ApiIntegrationTests`)
16. `POST /api/v1/users` returns `401` with an invalid `Authorization: Bearer` value (matches `CreateUser_WithInvalidBearerToken_ReturnsUnauthorized` in `ApiIntegrationTests`)
17. `PUT /api/v1/users/1` returns `401` with an invalid `Authorization: Bearer` value (matches `UpdateUser_WithInvalidBearerToken_ReturnsUnauthorized` in `ApiIntegrationTests`)
18. `DELETE /api/v1/users/1` returns `401` with an invalid `Authorization: Bearer` value (matches `DeleteUser_WithInvalidBearerToken_ReturnsUnauthorized` in `ApiIntegrationTests`)
19. `POST /api/v1/users` returns `401` with an empty `Authorization: Bearer` credential (matches `CreateUser_WithEmptyBearerToken_ReturnsUnauthorized` in `ApiIntegrationTests`)
20. `PUT /api/v1/users/1` returns `401` with an empty `Authorization: Bearer` credential (matches `UpdateUser_WithEmptyBearerToken_ReturnsUnauthorized` in `ApiIntegrationTests`)
21. `DELETE /api/v1/users/1` returns `401` with an empty `Authorization: Bearer` credential (matches `DeleteUser_WithEmptyBearerToken_ReturnsUnauthorized` in `ApiIntegrationTests`)
22. `POST /api/v1/users` returns `401` with a whitespace-only `Authorization: Bearer` credential (matches `CreateUser_WithWhitespaceOnlyBearerToken_ReturnsUnauthorized` in `ApiIntegrationTests`)
23. `PUT /api/v1/users/1` returns `401` with a whitespace-only `Authorization: Bearer` credential (matches `UpdateUser_WithWhitespaceOnlyBearerToken_ReturnsUnauthorized` in `ApiIntegrationTests`)
24. `DELETE /api/v1/users/1` returns `401` with a whitespace-only `Authorization: Bearer` credential (matches `DeleteUser_WithWhitespaceOnlyBearerToken_ReturnsUnauthorized` in `ApiIntegrationTests`)
25. `POST /api/v1/users` returns `401` with a `Basic` authorization scheme (matches `CreateUser_WithBasicAuthorizationScheme_ReturnsUnauthorized` in `ApiIntegrationTests`)
26. `PUT /api/v1/users/1` returns `401` with a `Basic` authorization scheme (matches `UpdateUser_WithBasicAuthorizationScheme_ReturnsUnauthorized` in `ApiIntegrationTests`)
27. `DELETE /api/v1/users/1` returns `401` with a `Basic` authorization scheme (matches `DeleteUser_WithBasicAuthorizationScheme_ReturnsUnauthorized` in `ApiIntegrationTests`)
28. `POST /api/v1/auth/login` with an empty `userName` returns `400` (matches `Login_EmptyUserName_ReturnsBadRequest` in `ApiIntegrationTests`)
29. `POST /api/v1/auth/login` with an empty `password` returns `400` (matches `Login_EmptyPassword_ReturnsBadRequest` in `ApiIntegrationTests`)
30. `POST /api/v1/auth/login` with a whitespace-only `userName` returns `400` (matches `Login_WhitespaceOnlyUserName_ReturnsBadRequest` in `ApiIntegrationTests`)
31. `POST /api/v1/auth/login` with a whitespace-only `password` returns `400` (matches `Login_WhitespaceOnlyPassword_ReturnsBadRequest` in `ApiIntegrationTests`)
32. `POST /api/v1/auth/login` with a wrong password returns `401`
33. `POST /api/v1/auth/login` with a wrong `userName` and valid dev password returns `401` (matches `Login_InvalidUserName_ReturnsUnauthorized` in `ApiIntegrationTests`)
34. Login with default dev credentials returns `200` with a JWT
35. `GET /api/v1/users` returns `200` with the JWT
36. `GET /api/v1/users/99999` returns `404` with the JWT (matches `GetUserById_NotFound_ReturnsNotFound` in `ApiIntegrationTests`)
37. Angular dev server returns `200` (unless `SKIP_FRONTEND=1`)

The numbered list above, `verify-stack.sh --help`, and the `make verify` row in the README must stay in sync. `VerifyStackSyncTests` in CI asserts the step count matches across those sources.

```bash
./scripts/verify-stack.sh
make verify

# API-only (no front-end dev server)
SKIP_FRONTEND=1 ./scripts/verify-stack.sh
make verify-api
```

Use this after starting `make run-api` (and `make run-frontend` for full-stack checks). See [manual-testing.md](manual-testing.md) for the pre-PR checklist.

## Related docs

- [faq.md](faq.md) — when to run smoke scripts, `status` vs `verify`, and common token or migrate failures
- [environment-variables.md](environment-variables.md) — script and application configuration
- [manual-testing.md](manual-testing.md) — pre-PR smoke and UI checklist
- [quick-start.md](quick-start.md) — install, run, and everyday commands
- [README — Verify the stack](../README.md#verify-the-stack) — overview and override examples
