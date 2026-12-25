# Day-2 development workflows

Practical commands for everyday work after you have completed [first-time setup](quick-start.md). For architecture and API details, see the [repository README](../README.md).

For short answers on `make build` vs `make ci`, cancelled GitHub Actions runs during rapid pushes, `health` vs `status` vs `verify`, and which Makefile targets to run after `git pull`, see [faq.md — build vs ci](faq.md#what-is-the-difference-between-make-build-and-make-ci), [faq.md — cancelled CI runs](faq.md#why-did-github-actions-cancel-my-ci-run), [faq.md — health vs status vs verify](faq.md#what-is-the-difference-between-make-health-make-status-and-make-verify), and [faq.md — setup and tooling](faq.md#setup-and-tooling).

## Daily development loop

Most days you only need three terminals:

```bash
# Terminal 1 — database (if not already running)
make db-up

# Terminal 2 — API
make run-api

# Terminal 3 — Angular dev server
make run-frontend
```

Quick checks:

```bash
make health    # API liveness only (GET /health); fails fast if the API is down
make status    # informational snapshot; never fails
make token     # JWT for curl or REST Client (API must be running; calls health first)
```

See [faq.md — health vs status vs verify](faq.md#what-is-the-difference-between-make-health-make-status-and-make-verify) when you are unsure which command to run. When to start the dev servers: [faq.md — `make run-api`](faq.md#when-should-i-run-make-run-api) and [faq.md — `make run-frontend`](faq.md#when-should-i-run-make-run-frontend).

Sign in at `http://localhost:4200` with `admin` / `123456789`.

## After pulling latest changes

```bash
git pull origin main
make install          # refresh npm/dotnet packages when lockfiles change
make migrate          # apply new EF Core migrations when Migrations/ changed
make ci               # compile check before you start coding
```

| What changed upstream | What to run |
|-----------------------|-------------|
| You are not sure which `make` target to use | `make help` — see [faq.md](faq.md#when-should-i-run-make-help) |
| New machine or missing CLI on `PATH` | `make check-deps` — see [faq.md](faq.md#when-should-i-run-make-check-deps) |
| `check-deps` warns `dotnet-ef` is missing | `make install-ef` — see [faq.md](faq.md#when-should-i-run-make-install-ef) |
| Unsure which dev servers or Docker are running | `make status` — see [faq.md](faq.md#when-should-i-run-make-status) |
| API is running but smoke tests fail immediately | `make health` — see [faq.md](faq.md#when-should-i-run-make-health) |
| You need a JWT for curl or `api-examples.http` | `make token` — see [faq.md](faq.md#when-should-i-run-make-token) |
| Runtime behavior changed and you need full-stack smoke checks | `make verify` — see [faq.md](faq.md#when-should-i-run-make-verify) |
| API-only runtime checks (no Angular dev server) | `make verify-api` — see [faq.md](faq.md#when-should-i-run-make-verify-api) |
| `package-lock.json` | `make install` or `cd front-end && npm ci` — see [faq.md — When should I run `make install`?](faq.md#when-should-i-run-make-install) |
| `*.csproj` / solution | `make install` or `cd UserManagementAPI && dotnet restore` — see [faq.md — When should I run `make install`?](faq.md#when-should-i-run-make-install) |
| `Migrations/` | `make migrate` (database container must be up) — see [faq.md](faq.md#when-should-i-run-make-migrate) |
| `docker-compose.yml` | Review connection string alignment; `make db-down && make setup` if ports or passwords changed — see [faq.md — `make db-down`](faq.md#when-should-i-run-make-db-down) and [faq.md — `make setup`](faq.md#when-should-i-run-make-setup) |
| Docs only | No runtime steps required |
| `UserManagementAPI/` only | `make build-api` and `make test-api` — see [faq.md — `make test-api`](faq.md#when-should-i-run-make-test-api) and [faq.md — `make build-api` / `make build-frontend`](faq.md#when-should-i-run-make-build-api-or-make-build-frontend) |
| `front-end/src/` only | `make build-frontend`, then `make test-frontend` or `make lint-frontend` as needed — see [faq.md — `make test-frontend`](faq.md#when-should-i-run-make-test-frontend) and [faq.md — `make build-api` / `make build-frontend`](faq.md#when-should-i-run-make-build-api-or-make-build-frontend) |

If migrations fail with a connection error, wait 15–30 seconds after `make db-up`, or run `make db-logs` to watch SQL Server startup.

## API-only workflow

You can develop and test the back end without the Angular dev server. When to run API-only smoke checks: [faq.md — When should I run `make verify-api`?](faq.md#when-should-i-run-make-verify-api).

```bash
make setup
make run-api
make verify-api       # SKIP_FRONTEND=1 smoke checks
make token            # JWT for curl or api-examples.http
```

Use [`api-examples.http`](api-examples.http) or the [curl examples](../README.md#try-it-with-curl) in the README. Endpoint source locations are in [code-map.md — API endpoints](code-map.md#api-endpoints-v1).

## Reset local state

| Goal | Command | Notes |
|------|---------|-------|
| First clone or need container plus schema | `make setup` | `db-up` + `migrate` — see [faq.md](faq.md#when-should-i-run-make-setup) |
| Start SQL Server after `db-down` | `make db-up` | Keeps existing data in the Docker volume — see [faq.md](faq.md#when-should-i-run-make-db-up) |
| Stop services | `make db-down` | Stops SQL Server container; API and front end stop when you close their terminals — see [faq.md](faq.md#when-should-i-run-make-db-down) |
| Debug SQL Server startup | `make db-logs` | Follow container logs (**Ctrl+C** stops tailing only) — see [faq.md](faq.md#when-should-i-run-make-db-logs) |
| Wipe database data | `make db-reset` | Removes the Docker volume and re-applies migrations — see [faq.md](faq.md#when-should-i-run-make-db-reset) |
| Clean build artifacts | `make clean` | Deletes .NET `bin`/`obj` and `front-end/dist` — see [faq.md](faq.md#when-should-i-run-make-clean) |
| Clear browser auth state | DevTools → Application → Local Storage → clear site data | Fixes stale JWT or fake-backend confusion |
| Full fresh compile | `make clean && make ci` | Matches a clean CI build locally |

## Before opening a pull request

```bash
make ci
```

When to run `make build`, `make ci`, `make test*`, or smoke checks: [faq.md — When should I run `make build`?](faq.md#when-should-i-run-make-build), [faq.md — When should I run `make ci`?](faq.md#when-should-i-run-make-ci), [faq.md — When should I run `make test`?](faq.md#when-should-i-run-make-test).

When you change Angular TypeScript or templates, also run `make lint-frontend` (TSLint is not part of CI). See [faq.md — When should I run `make lint-frontend`?](faq.md#when-should-i-run-make-lint-frontend) and [CONTRIBUTING.md — Pull requests](../CONTRIBUTING.md#pull-requests).

When your change affects runtime behavior (API, auth, database, scripts, or front-end API calls), also run `make verify` or `make verify-api` and follow [manual-testing.md](manual-testing.md).

Documentation-only changes don't require `make verify`; `make ci` is still the minimum check before opening a PR.

If you change dev login defaults, `GET /health` liveness strings, or `verify-stack.sh` steps, update every guarded file path — `make test-api` runs **documentation sync guards** that fail CI on drift. See [SECURITY.md — Documentation sync guards (CI)](../SECURITY.md#documentation-sync-guards-ci), [manual-testing.md — Documentation sync guards](manual-testing.md#documentation-sync-guards), [ci-and-builds.md — Documentation sync guards](ci-and-builds.md#documentation-sync-guards), and [solution-structure.md — UserManagement.API.Tests](solution-structure.md#usermanagementapitests).

In VS Code, **Terminal → Run Task… → ci** (or **test**, **lint-frontend**, **verify**, **verify-api**, **clean**, **db-down**, **db-logs**, **db-reset**) runs the same Makefile targets from [`.vscode/tasks.json`](../.vscode/tasks.json). See [vscode-setup.md](vscode-setup.md).

## When something is wrong

```mermaid
flowchart TD
    start([Something failed]) --> kind{What failed?}
    kind -->|make ci| ci[Node 16? See ci-and-builds.md]
    kind -->|make migrate| db[SQL up? make db-logs, wait, retry]
    kind -->|make verify| verify[make status — is API and DB up?]
    kind -->|UI login| ui[Fake backend removed? Clear localStorage]
    kind -->|401 on API| auth[make token — JWT expired? Log in again]
    ci --> done([See README troubleshooting])
    db --> done
    verify --> done
    ui --> done
    auth --> done
```

| Symptom | First step | Doc |
|---------|------------|-----|
| `make ci` — OpenSSL / Webpack error | Switch to Node.js 16 (`.nvmrc`) | [ci-and-builds.md](ci-and-builds.md) |
| Migration connection refused | `make db-logs`, wait, `make migrate` | [database.md](database.md) |
| `make verify` fails on front end | Confirm `make run-frontend` is running, or use `make verify-api` | [scripts.md](scripts.md) |
| Login works in curl but not browser | Clear `localStorage` for `http://localhost:4200`; confirm `environment.apiUrl` | [front-end-auth.md](front-end-auth.md) |
| `401` on `/users` | Re-login; token may have expired (7-day lifetime) | [faq.md](faq.md) |
| `make ci` — `DevCredentialsSyncTests`, `HealthLivenessSyncTests`, `VerifyStackSyncTests`, `VsCodeTasksSyncTests`, or `MakefileSyncTests` | Align API code, scripts, tasks, Makefile, and every doc path cited in the test failure | [ci-and-builds.md — Documentation sync guards](ci-and-builds.md#documentation-sync-guards) |

Full troubleshooting table: [README — Troubleshooting](../README.md#troubleshooting).

## Related docs

- [faq.md](faq.md) — daily Makefile commands, `health` vs `status` vs `verify`, and troubleshooting shortcuts
- [quick-start.md](quick-start.md) — first-time install and verify
- [onboarding.md](onboarding.md) — reading order and first tasks
- [scripts.md](scripts.md) — when to use `status` vs `verify`
- [manual-testing.md](manual-testing.md) — pre-PR checklist
- [ci-and-builds.md](ci-and-builds.md) — CI vs local smoke checks and sync-guard troubleshooting
- [CONTRIBUTING.md](../CONTRIBUTING.md) — branch workflow and PR expectations
- [code-map.md](code-map.md) — where to change API, auth, schema, and UI
