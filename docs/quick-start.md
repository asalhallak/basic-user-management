# Quick start

A one-page checklist to run the stack locally. For a guided reading order and first tasks, see [onboarding.md](onboarding.md). For architecture, API details, and troubleshooting, see the [repository README](../README.md).

## Prerequisites

Install [.NET SDK 3.1+](https://dotnet.microsoft.com/download), [Node.js 16](https://nodejs.org/) (see `.nvmrc`), [Docker](https://www.docker.com/), and [curl](https://curl.se/). Then verify:

```bash
make check-deps
```

## First-time setup

From the repository root:

```bash
make install   # npm install, dotnet restore, dotnet-ef tool
make setup     # start SQL Server and apply migrations
```

## Run the application

Use two terminals:

```bash
# Terminal 1 — API at http://localhost:5000
make run-api

# Terminal 2 — Angular at http://localhost:4200
make run-frontend
```

Open `http://localhost:4200` and sign in with:

| Field | Value |
|-------|-------|
| Username | `admin` |
| Password | `123456789` |

## Verify everything works

With the API running (and the front end for full-stack checks):

```bash
make status          # quick report: what is running right now
make health          # API liveness first (same probe verify-stack uses)
make verify          # full stack (database + API + front end)
make verify-api      # API only (SKIP_FRONTEND=1)
```

`make health` expects HTTP `200` and body `Healthy` (no JWT). Manual alternative: `curl -s http://localhost:5000/health`. Response shape: [api-responses.md — Health](api-responses.md#health-liveness).

## Everyday commands

| Command | Purpose |
|---------|---------|
| `make help` | List all Makefile targets |
| `make status` | Show whether database, API, and front end are running |
| `make health` | Confirm `GET /health` returns `200` and body `Healthy` (API must be running) |
| `make token` | `GET /health`, then print a JWT for curl or REST Client |
| `make build` | Build API and front end |
| `make test` | Run API and front-end unit tests (after `make build`) |
| `make lint-frontend` | Run TSLint on the Angular app |
| `make ci` | Same build steps as GitHub Actions (build + test; no database) |
| `make clean` | Remove .NET `bin`/`obj` and `front-end/dist` (use before `make build` after branch switches) |
| `make db-down` | Stop the SQL Server container |
| `make db-logs` | Follow SQL Server container logs |
| `make db-reset` | Wipe data and re-apply migrations |

Not sure which command fits your situation? See [faq.md](faq.md) — each `make` target above has a **When should I run…** entry (search the page for `make help`, `make ci`, `make test`, or `make verify`). Database connection details, migrations, and sqlcmd examples: [database.md](database.md).

## Before opening a pull request

From the repository root:

```bash
make ci
```

When you change Angular TypeScript or templates, also run `make lint-frontend` (TSLint is not part of CI) — see [faq.md — When should I run `make lint-frontend`?](faq.md#when-should-i-run-make-lint-frontend). When runtime behavior changed, run `make verify` (or `make verify-api` for API-only work) and follow [manual-testing.md](manual-testing.md); see [faq.md — `make verify`](faq.md#when-should-i-run-make-verify) and [faq.md — `make verify-api`](faq.md#when-should-i-run-make-verify-api). For how `make ci` compares to `make test` / `make build`, see [faq.md — `make ci`](faq.md#when-should-i-run-make-ci) and [faq.md — `make test`](faq.md#when-should-i-run-make-test).

Documentation-only changes don't require `make verify`; `make ci` is still the minimum check before opening a PR.

In VS Code, **Terminal → Run Task… → ci** (or **test**) runs the same Makefile targets without a shell alias.

See [onboarding.md — Before you open a pull request](onboarding.md#before-you-open-a-pull-request) and [CONTRIBUTING.md — Pull requests](../CONTRIBUTING.md#pull-requests).

## Test the API

- **VS Code:** See [`vscode-setup.md`](vscode-setup.md) to debug the API (F5) or run Makefile tasks from **Terminal → Run Task…** (`check-deps`, `install`, `setup`, `run-api`, `run-frontend`, `health`, `verify`, `ci`, and others).
- **REST Client:** See [`rest-client-guide.md`](rest-client-guide.md) for setup, then send requests from [`api-examples.http`](api-examples.http).
- **Response shapes:** See [`api-responses.md`](api-responses.md) for example JSON bodies returned by each endpoint.
- **Errors and edge cases:** See [`api-errors.md`](api-errors.md) for `401`/`404`/`409` behavior, duplicate `loginName`, and missing-user handling.
- **curl:** obtain a JWT and call the users API (replace `1` with a real user ID from the list response):

```bash
TOKEN=$(make token)
curl -s -H "Authorization: Bearer $TOKEN" http://localhost:5000/api/v1/users
curl -s -H "Authorization: Bearer $TOKEN" http://localhost:5000/api/v1/users/1
```

More examples (create, update, delete): [README — Try it with curl](../README.md#try-it-with-curl).

## Authentication flow

```mermaid
sequenceDiagram
    participant Browser as Angular SPA
    participant API as UserManagement.API
    participant Auth as AuthService

    Browser->>API: POST /api/v1/auth/login
    API->>Auth: Validate credentials
    Auth-->>API: JWT
    API-->>Browser: 200 + token
    Browser->>API: GET /api/v1/users (Authorization: Bearer token)
    API-->>Browser: 200 + user list
```

Login uses hardcoded development credentials. User CRUD records live in SQL Server and are separate from login accounts. See [Authentication vs user data](../README.md#authentication-vs-user-data) in the README.

Angular route guards and JWT interceptors improve UX; the API enforces every request independently. See [client-server-auth.md](client-server-auth.md) for how those layers differ and why curl can bypass the SPA.

## When something fails

| Symptom | Quick fix |
|---------|-----------|
| Migration connection error | Run `make migrate` from the repo root (waits for SQL Server **healthy** via `scripts/wait-for-db.sh`). If it still fails, `make db-logs`, wait, and retry `make migrate` |
| Strange compile or test errors after `git pull` / branch switch | `make clean` then `make build` or `make ci` — see [faq.md — `make clean`](faq.md#when-should-i-run-make-clean) |
| API unreachable | Run `make health` for a quick check, then confirm `make run-api` is running on port 5000 |
| Front end cannot reach API | Check `front-end/src/environments/environment.ts` → `apiUrl` |
| `401` on user endpoints | Log in again; JWT may have expired |

Full troubleshooting: [README — Troubleshooting](../README.md#troubleshooting). Common questions: [faq.md](faq.md).

For everyday work after the first setup, see [day-2-workflows.md](day-2-workflows.md).

## Related docs

- [faq.md](faq.md) — `make setup` vs `migrate`, smoke checks, auth vs users, and common pitfalls
- [onboarding.md](onboarding.md) — reading order, first tasks, and documentation sync guards before your first PR
- [day-2-workflows.md](day-2-workflows.md) — daily loop, `git pull` follow-up, and troubleshooting flow
- [manual-testing.md](manual-testing.md) — pre-PR checklist beyond `make ci`
- [ci-and-builds.md](ci-and-builds.md) — what `make ci` covers vs runtime `make verify`
- [docs/README.md](README.md) — full documentation index
- [CONTRIBUTING.md](../CONTRIBUTING.md) — branch workflow and pull request expectations
