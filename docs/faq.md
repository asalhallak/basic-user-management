# Frequently asked questions

Short answers to common setup and behavior questions. For step-by-step setup, see [quick-start.md](quick-start.md). For everyday Makefile workflows after first setup (daily loop, `git pull` follow-up, resets), see [day-2-workflows.md](day-2-workflows.md). For the contributor workflow, build targets, and pull request checklist, see [CONTRIBUTING.md](../CONTRIBUTING.md). For full troubleshooting, see [README — Troubleshooting](../README.md#troubleshooting).

## Setup and tooling

### Which Node.js version should I use?

Use **Node.js 16** (see `.nvmrc`, `front-end/package.json` `engines`, and [CI](../.github/workflows/ci.yml)). Angular 11 can fail on Node 17+ with OpenSSL/Webpack errors (`ERR_OSSL_EVP_UNSUPPORTED`).

**Fix (pick one):**

1. **Recommended:** install Node 16 (`nvm use` when `.nvmrc` is present).
2. **Stay on Node 17+:** use Makefile targets or [`npm-front-end.sh`](../scripts/npm-front-end.sh), which set `NODE_OPTIONS=--openssl-legacy-provider` when the active Node major differs from `.nvmrc` — for example `make build-frontend`, `make run-frontend`, `make test-frontend`, `make lint-frontend`, or `make ci`.
3. **Manual:** `cd front-end` and `NODE_OPTIONS=--openssl-legacy-provider npm run build` (or export `NODE_OPTIONS` before other `npm` commands).

Details: [ci-and-builds.md](ci-and-builds.md) and [scripts.md — npm-front-end.sh](scripts.md#npm-front-endsh).

### When should I run `make check-deps`?

**`make check-deps`** runs [`scripts/check-deps.sh`](../scripts/check-deps.sh). It exits **`1`** when a required tool is missing (Docker with the Compose V2 plugin, .NET SDK, Node.js, npm, or curl) and **`0`** when everything required is on `PATH`, even if optional tooling or version alignment produces warnings.

| Situation | Prefer |
|-----------|--------|
| First clone on a new machine | `make check-deps` before `make install` |
| `make setup`, `docker compose`, or `make migrate` fails with “command not found” | `make check-deps` to see which prerequisite is missing |
| You upgraded Node, .NET, or Docker | Re-run `make check-deps` — version warnings point at `.nvmrc` and CI expectations |
| Day-to-day compile and test after setup | Usually skip — `make ci` assumes tools are already installed |

VS Code: **Terminal → Run Task… → check-deps**. For warning meanings (for example missing `dotnet-ef`), see [Why does `make check-deps` print warnings but still exit 0?](#why-does-make-check-deps-print-warnings-but-still-exit-0). See [quick-start.md — Prerequisites](quick-start.md#prerequisites), [scripts.md — check-deps.sh](scripts.md#check-depssh), and [glossary.md](glossary.md).

### When should I run `make help`?

**`make help`** prints every root Makefile target and the one-line description from its `##` comment — the same output as **Terminal → Run Task… → help** in VS Code. It does not install packages, start Docker, or run tests.

| Situation | Prefer |
|-----------|--------|
| You forgot which Makefile shortcut exists | `make help` before grepping the Makefile |
| A doc mentions `make verify-api` but you are unsure of related targets | `make help` — then see [Makefile shortcuts](../README.md#makefile-shortcuts) for the full table |
| You are writing docs or CONTRIBUTING steps | Confirm the exact target name matches `help` output (and README when the target is `##`-documented) |

After `make help`, open [glossary.md](glossary.md) or [faq.md](faq.md) for when to run specific commands. See [quick-start.md](quick-start.md), [scripts.md](scripts.md), and [vscode-setup.md — Run tasks from the editor](vscode-setup.md#run-tasks-from-the-editor).

### Why did GitHub Actions cancel my CI run?

The workflow uses **cancel-in-progress** concurrency: when you push new commits to an open pull request (or to `main`) while a build for that ref is still running, GitHub cancels the older run and starts a fresh one for the latest commit. That avoids queueing redundant builds during rapid iteration.

A run with status **cancelled** is normal in that situation — it is not a test failure. Wait for the newest run to finish, or open the latest workflow run on the PR checks tab. Details: [ci-and-builds.md — Workflow concurrency](ci-and-builds.md#workflow-concurrency).

### Why does `make check-deps` print warnings but still exit 0?

`check-deps` **fails** (exit `1`) only when a required tool is missing: Docker with the Compose V2 plugin, .NET SDK, Node.js, npm, or curl. It **warns** (exit `0`) when optional tooling is missing or when versions are misaligned with this repo:

| Warning | Meaning |
|---------|---------|
| `dotnet-ef` not installed | Run `make install-ef` before `make migrate`, or **Terminal → Run Task… → install-ef** in VS Code |
| `dotnet-ef` major version is not 5 | Run `make install-ef` to install EF Core 5–compatible **5.0.17** (see `DOTNET_EF_VERSION` in the `Makefile`) |
| .NET SDK below 3.1 | This solution targets ASP.NET Core 3.1 — install a 3.1+ SDK |
| Node.js major version not 16 | Prefer Node 16; otherwise use `make build-frontend` / `make ci` (they call `npm-front-end.sh`) or set `NODE_OPTIONS=--openssl-legacy-provider` before raw `npm` in `front-end/` |

Treat warnings as setup hints, not blockers. See [scripts.md — check-deps.sh](scripts.md#check-depssh).

### Can I set `API_URL` or `FRONTEND_URL` with a trailing slash?

Yes. `scripts/defaults.sh` strips trailing slashes from both variables before building paths such as `${API_URL}/health` or `${API_URL}/api/v1/users`, so `http://localhost:5000/` and `http://localhost:5000` behave the same in `make health`, `make token`, `make status`, and `verify-stack.sh`. The Angular app uses `apiUrl` in `environment.ts` separately — normalize that value yourself if you change it. See [environment-variables.md — Shell script variables](environment-variables.md#shell-script-variables).

### What is the difference between `make build` and `make ci`?

| Command | npm install | Tests | Matches GitHub Actions? |
|---------|-------------|-------|-------------------------|
| `make build` | Assumes `front-end/node_modules` already exists | No — compile only | No |
| `make ci` | `npm ci` (strict lockfile) in `front-end/` | Yes — `dotnet test` and headless Karma | Yes |

Use **`make build`** (or `make build-api` / `make build-frontend`) while iterating locally. Run **`make test`** after `make build` when you want unit tests without reinstalling npm packages. Run **`make ci`** before opening a pull request so your branch matches CI. Neither target starts Docker or dev servers — use `make verify` when you need a runtime smoke check. Details: [ci-and-builds.md — CI vs local build differences](ci-and-builds.md#ci-vs-local-build-differences) and [glossary.md](glossary.md).

### When should I run `make build`?

**`make build`** runs **`make build-api`** then **`make build-frontend`**: it compiles the full solution using existing `node_modules` (no `npm ci`, no unit tests). It does not start Docker, SQL Server, or dev servers.

| Situation | Prefer |
|-----------|--------|
| You changed both `UserManagementAPI/` and `front-end/src/` and want a quick compile | `make build` |
| You only touched one stack | `make build-api` or `make build-frontend` — see [When should I run `make build-api` or `make build-frontend`?](#when-should-i-run-make-build-api-or-make-build-frontend) |
| Before opening or updating a pull request | `make ci` — matches GitHub Actions (`npm ci` + unit tests) |
| After `git pull` when `package-lock.json` or `.csproj` dependencies changed | `make install` first, then `make build` or `make ci` |
| Strange compile errors after switching branches | `make clean` then `make build` |

Run **`make test`** after `make build` when you want unit tests without reinstalling npm packages. On Node 17+, the front-end step sets `NODE_OPTIONS=--openssl-legacy-provider` via [`scripts/npm-front-end.sh`](../scripts/npm-front-end.sh). VS Code: run **build-api** and **build-frontend** tasks separately, or use **ci** when you want the full GitHub Actions-equivalent pipeline. See [What is the difference between `make build` and `make ci`?](#what-is-the-difference-between-make-build-and-make-ci), [ci-and-builds.md — Local equivalents](ci-and-builds.md#local-equivalents), and [glossary.md](glossary.md).

### When should I run `make build-api` or `make build-frontend`?

**`make build-api`** compiles the .NET solution only (`dotnet build` in `UserManagementAPI/`). **`make build-frontend`** runs a production Angular build via [`scripts/npm-front-end.sh`](../scripts/npm-front-end.sh) and writes output under `front-end/dist/`. **`make build`** runs both in sequence. None of these targets run unit tests, run `npm ci`, or start Docker or dev servers.

| Situation | Prefer |
|-----------|--------|
| You changed only C# under `UserManagementAPI/` | `make build-api`, then `make test-api` when you want tests |
| You changed only files under `front-end/src/` | `make build-frontend`, then `make test-frontend` or `make lint-frontend` as needed |
| You touched both stacks | `make build` or run `build-api` and `build-frontend` separately |
| Before opening a pull request | `make ci` — matches GitHub Actions (`npm ci` + headless tests) |
| Strange compile errors after switching branches | `make clean` then `make build` or targeted `build-*` targets |

Requires `make install` (or at least existing `node_modules` and restored NuGet packages). On Node 17+, the Makefile sets `NODE_OPTIONS=--openssl-legacy-provider` for `build-frontend` the same way as `make run-frontend` and `make ci`. See [What is the difference between `make build` and `make ci`?](#what-is-the-difference-between-make-build-and-make-ci), [What is the difference between `make test`, `make test-api`, and `make test-frontend`?](#what-is-the-difference-between-make-test-make-test-api-and-make-test-frontend), [ci-and-builds.md — Local equivalents](ci-and-builds.md#local-equivalents), and [glossary.md](glossary.md).

### When should I run `make install`?

Run **`make install`** once after cloning the repository, on a new machine, or whenever `package-lock.json` or a `.csproj` / `packages.config` dependency changes. It runs `npm install` in `front-end/`, `dotnet restore` in `UserManagementAPI/`, and **`make install-ef`** so the global `dotnet-ef` tool is available for `make migrate`.

| Situation | Command |
|-----------|---------|
| First clone or fresh checkout | `make check-deps` then `make install` |
| Someone updated `package-lock.json` on `main` | `git pull` then `make install` (or `cd front-end && npm ci` when you want a lockfile-exact tree like CI) |
| Day-to-day compile after dependencies are installed | `make build` or `make ci` — neither re-runs `npm install` for you |
| You need EF migrations but `check-deps` warned about `dotnet-ef` | `make install-ef` (included in `make install`) |

VS Code: **Terminal → Run Task… → install** or **install-ef**. See [quick-start.md](quick-start.md), [glossary.md](glossary.md), and [vscode-setup.md](vscode-setup.md).

### When should I run `make install-ef`?

**`make install-ef`** installs the global **`dotnet-ef`** tool when it is not already on your `PATH`. `make migrate` and `dotnet ef database update` need that tool; **`make install`** runs **`install-ef`** automatically, so you usually only call it alone when `dotnet-ef` is missing but npm/dotnet dependencies are already restored.

| Situation | Prefer |
|-----------|--------|
| `make check-deps` warns that `dotnet-ef` is not installed | `make install-ef` (or full `make install`) |
| `make migrate` fails with `dotnet ef` / `dotnet-ef` not found | `make install-ef`, then retry `make migrate` |
| Fresh clone before first `make setup` | `make install` — covers `install-ef` plus npm and .NET restore |
| You already ran `make install` successfully | Skip — `install-ef` is idempotent but redundant |

The target installs or updates the global tool to **5.0.17**, matching **EF Core 5.0.x** in `UserManagement.DataAccess.EFCore` (`DOTNET_EF_VERSION` in the root `Makefile`). A newer global `dotnet-ef` (for example 8.x or 9.x) can break `make migrate` against this sample. When the pinned version is already installed, it prints **OK: dotnet-ef 5.0.17 already installed**.

After install, ensure your shell `PATH` includes the .NET tools directory (often `~/.dotnet/tools`). VS Code: **Terminal → Run Task… → install-ef**. See [database.md — Migrations](database.md#migrations), [scripts.md — check-deps.sh](scripts.md#check-depssh), [technology-stack.md](technology-stack.md), and [glossary.md](glossary.md).

### When should I run `make db-reset`?

Use **`make db-reset`** when you need a **fresh SQL Server database** on the same machine — it deletes the Docker volume, then runs `make setup` (`db-up` + `make migrate`). All `Users` and `Address` rows are gone afterward; the dev login (`admin` / `123456789`) is unchanged because it is hardcoded in `AuthService`, not stored in the database.

| Situation | Prefer |
|-----------|--------|
| Corrupt or experimental schema/data you want to discard | `make db-reset` |
| Migrations failed partway and you want a clean volume | `make db-reset` (or `make db-logs` first to read SQL Server startup errors) |
| Normal schema update after `git pull` | `make migrate` only — keeps existing user rows |
| Container stopped but data should stay | `make db-up` — does not remove the volume |

Stop the API (and any open DB clients) before resetting so nothing holds connections to the old volume. Details: [database.md — Reset the database](database.md#reset-the-database), [day-2-workflows.md — Reset local state](day-2-workflows.md#reset-local-state), and [glossary.md](glossary.md).

### When should I run `make clean`?

**`make clean`** deletes .NET `bin`/`obj` folders and `front-end/dist`. It does **not** remove `front-end/node_modules`, Docker volumes, or the SQL Server database.

| Situation | Prefer |
|-----------|--------|
| Strange compile or test errors after switching branches | `make clean` then `make build` or `make ci` |
| You want a from-scratch compile matching a clean CI agent | `make clean && make ci` |
| Normal day-to-day iteration | `make build` — no clean needed |
| You need a fresh database | `make db-reset` — not `make clean` |

VS Code: **Terminal → Run Task… → clean**. See [day-2-workflows.md — Reset local state](day-2-workflows.md#reset-local-state), [ci-and-builds.md — Local equivalents](ci-and-builds.md#local-equivalents), and [glossary.md](glossary.md).

### What is the difference between `make test`, `make test-api`, and `make test-frontend`?

All three run unit tests **without** Docker, dev servers, or `npm ci`. Run **`make build`** (or the matching `build-api` / `build-frontend` target) first so binaries and `node_modules` exist.

| Command | Scope | Typical use |
|---------|-------|-------------|
| `make test-api` | .NET xUnit only (includes documentation sync guards) | API, scripts, or docs changes |
| `make test-frontend` | Angular Karma once (ChromeHeadless) | Front-end TypeScript or template changes |
| `make test` | `test-api` then `test-frontend` | You touched both stacks and already built |

For a pull request, **`make ci`** still matches GitHub Actions (restore, build, test, `npm ci`, production front-end build, and headless tests). Use the `make test*` targets for faster feedback after a local build. See [When should I run `make test`?](#when-should-i-run-make-test), [When should I run `make test-api`?](#when-should-i-run-make-test-api), [When should I run `make test-frontend`?](#when-should-i-run-make-test-frontend), [ci-and-builds.md — Local equivalents](ci-and-builds.md#local-equivalents), and [glossary.md](glossary.md).

### When should I run `make test-api`?

Run **`make test-api`** when you changed the **.NET solution** and want fast feedback without running Angular tests or `npm ci`. It runs the same xUnit suite as GitHub Actions, including **documentation sync guards** (`DevCredentialsSyncTests`, `HealthLivenessSyncTests`, `VerifyStackSyncTests`, `VsCodeTasksSyncTests`, `MakefileSyncTests`).

| Situation | Prefer |
|-----------|--------|
| You edited `UserManagementAPI/`, shell scripts, Makefile, or guarded docs | `make build-api` then `make test-api` |
| You only changed `front-end/src/` | `make test-frontend` — see [When should I run `make test-frontend`?](#when-should-i-run-make-test-frontend) |
| Before opening a PR (full CI parity) | `make ci` — see [When should I run `make ci`?](#when-should-i-run-make-ci) |
| Sync guard failure after README/Makefile/script edits | Fix every path cited in the test output and [solution-structure.md — UserManagement.API.Tests](solution-structure.md#usermanagementapitests), then re-run `make test-api` |

Run **`make build-api`** (or `make build`) first so `dotnet test` can use compiled assemblies. On Ubuntu 22.04+, a missing `libssl.so.1.1` error means install **libssl1.1** as described in [ci-and-builds.md — .NET Core 3.1 and OpenSSL on Ubuntu](ci-and-builds.md#net-core-31-and-openssl-on-ubuntu). VS Code: **Terminal → Run Task… → test-api**. See [ci-and-builds.md — Local equivalents](ci-and-builds.md#local-equivalents) and [glossary.md](glossary.md).

### When should I run `make test-frontend`?

Run **`make test-frontend`** when you changed **Angular TypeScript, templates, or Karma specs** and want headless unit tests without rebuilding the API or running xUnit. It uses the same Karma command as CI (`ChromeHeadless`, single run).

| Situation | Prefer |
|-----------|--------|
| You edited `front-end/src/` or `*.spec.ts` files | `make build-frontend` then `make test-frontend` |
| You also want TSLint before a PR | Add **`make lint-frontend`** — CI does not run lint |
| You changed both stacks | `make test` after `make build` — see [When should I run `make test`?](#when-should-i-run-make-test) |
| Before opening a PR | `make ci` still runs production `npm run build` plus these tests |

Requires `npm install` in `front-end/` (or `make install`). On Node 17+, the Makefile sets `NODE_OPTIONS=--openssl-legacy-provider` via [`scripts/npm-front-end.sh`](../scripts/npm-front-end.sh). VS Code: **Terminal → Run Task… → test-frontend**. See [ci-and-builds.md — Local equivalents](ci-and-builds.md#local-equivalents) and [glossary.md](glossary.md).

### When should I run `make test`?

Run **`make test`** when you changed **both** the .NET solution and the Angular app and want **all unit tests** in one command without the extra restore and `npm ci` steps that **`make ci`** performs. It runs **`make test-api`** then **`make test-frontend`** in sequence — same suites as CI, but only after you have already built.

| Situation | Prefer |
|-----------|--------|
| Full-stack feature touching API and `front-end/src/` | `make build` then `make test` |
| Only `UserManagementAPI/` or guarded docs/scripts | `make test-api` — see [When should I run `make test-api`?](#when-should-i-run-make-test-api) |
| Only Angular sources or specs | `make test-frontend` — see [When should I run `make test-frontend`?](#when-should-i-run-make-test-frontend) |
| Before opening a PR (lockfile-clean install + production front-end build) | `make ci` — see [When should I run `make ci`?](#when-should-i-run-make-ci) |

Requires **`make build`** (or `build-api` + `build-frontend`) and **`make install`** (or existing `node_modules` plus restored NuGet packages). It does **not** start Docker or dev servers. VS Code: **Terminal → Run Task… → test** (runs the composite Makefile target). For how the three test commands differ, see [What is the difference between `make test`, `make test-api`, and `make test-frontend`?](#what-is-the-difference-between-make-test-make-test-api-and-make-test-frontend). See [ci-and-builds.md — Local equivalents](ci-and-builds.md#local-equivalents) and [glossary.md](glossary.md).

### When should I run `make ci`?

Run **`make ci`** when you want the **same compile and unit-test steps as GitHub Actions** on your machine. It does **not** start Docker, SQL Server, or dev servers — a green `make ci` means the solution builds and unit tests pass, not that the stack runs end-to-end.

| Situation | Prefer |
|-----------|--------|
| Before opening or updating a pull request | `make ci` |
| After `git pull` when you want a quick compile check | `make ci` (see also `make migrate` when `Migrations/` changed) |
| Faster iteration after you already ran `make install` | `make build` or targeted `make test-api` / `make test-frontend` |
| You changed Angular TypeScript or templates | Also run **`make lint-frontend`** — CI does not run TSLint |
| You changed API routes, auth, database wiring, or front-end API calls | `make verify` or `make verify-api` after `make setup` and `make run-api` |
| Strange build errors after switching branches | `make clean && make ci` |

`make ci` uses **`npm ci`** in `front-end/` (clean install from `package-lock.json`), while day-to-day **`make build`** reuses existing `node_modules`. On Node 17+, front-end steps set `NODE_OPTIONS=--openssl-legacy-provider` via [`scripts/npm-front-end.sh`](../scripts/npm-front-end.sh); GitHub Actions uses Node 16 per [`.nvmrc`](../.nvmrc). VS Code: **Terminal → Run Task… → ci**. See [ci-and-builds.md — What CI runs](ci-and-builds.md#what-ci-runs), [manual-testing.md](manual-testing.md), and [glossary.md](glossary.md).

### When should I run `make lint-frontend`?

**`make lint-frontend`** runs TSLint on the Angular project via [`scripts/npm-front-end.sh`](../scripts/npm-front-end.sh). GitHub Actions **`make ci`** does **not** run lint — only compile, unit tests, and a production build — so lint failures will not block CI unless you run them locally.

| Situation | Prefer |
|-----------|--------|
| You changed TypeScript, HTML templates, or styles under `front-end/src/` | `make lint-frontend` before opening a PR |
| You only changed API, docs, or scripts | Skip — no Angular sources touched |
| You already ran `make ci` but did not lint | Run **`make lint-frontend`** when front-end files changed; `make test-frontend` does not replace lint |

Requires `npm install` in `front-end/` (or `make install`). On Node 17+, the Makefile sets `NODE_OPTIONS=--openssl-legacy-provider` the same way as `make build-frontend` and `make test-frontend`. VS Code: **Terminal → Run Task… → lint-frontend**. See [ci-and-builds.md — Local equivalents](ci-and-builds.md#local-equivalents), [CONTRIBUTING.md — Pull requests](../CONTRIBUTING.md#pull-requests), and [glossary.md](glossary.md).

### What is the difference between `make setup`, `make db-up`, and `make migrate`?

These three targets overlap but serve different steps. **`make setup`** is the usual first-time bootstrap: it runs **`make db-up`** (start the SQL Server container) then **`make migrate`** (wait for the database, then apply EF Core migrations). Neither `db-up` nor `migrate` removes existing data in the Docker volume.

| Goal | Command |
|------|---------|
| First clone or you need both container and schema | `make setup` |
| Container was stopped but the volume should stay | `make db-up` only |
| You pulled new migrations and the container is already running | `make migrate` only |
| You need an empty database | `make db-reset` (wipes the volume, then `make setup`) |

`make migrate` does not start Docker — if the `db` service is down, run `make db-up` or `make setup` first. VS Code: **setup**, **db-up**, or run migrations via **setup** after **db-up**. See [database.md](database.md), [quick-start.md](quick-start.md), and [glossary.md](glossary.md).

### When should I run `make setup`?

**`make setup`** runs **`make db-up`** then **`make migrate`**: it starts the SQL Server container and applies pending EF Core migrations. It does **not** remove the Docker volume, so existing `Users` and `Address` rows stay on disk.

| Situation | Prefer |
|-----------|--------|
| First clone after `make install` | `make setup` before `make run-api` or smoke checks |
| You need container and schema in one step | `make setup` |
| `db` is already running but `Migrations/` changed after `git pull` | `make migrate` only — see [When should I run `make migrate`?](#when-should-i-run-make-migrate) |
| Database was stopped with `make db-down` and schema unchanged | `make db-up` — not full `setup` unless migrations may have changed |
| Empty or corrupt database | `make db-reset` — wipes the volume, then runs `make setup` |

Prerequisites: Docker with Compose V2 (`make check-deps`), and `dotnet-ef` (`make install` or `make install-ef`). VS Code: **Terminal → Run Task… → setup**. For how `setup` relates to `db-up` and `migrate`, see [What is the difference between `make setup`, `make db-up`, and `make migrate`?](#what-is-the-difference-between-make-setup-make-db-up-and-make-migrate). See [quick-start.md](quick-start.md), [database.md — Start and stop](database.md#start-and-stop), and [glossary.md](glossary.md).

### When should I run `make migrate`?

**`make migrate`** runs [`wait-for-db.sh`](../scripts/wait-for-db.sh) until the SQL Server container is ready, then applies pending EF Core migrations with `dotnet ef database update`. The Makefile retries the EF step up to **three** times with **5 seconds** between failures when the container is healthy but the first connection still fails. It does **not** start Docker or wipe the volume — existing `Users` and `Address` rows stay on disk.

| Situation | Prefer |
|-----------|--------|
| You pulled commits that added files under `Migrations/` | `make migrate` after `make db-up` or when `db` is already running |
| You added a local migration after editing entities | `make migrate` — same as above |
| First clone and empty database | `make setup` — runs `db-up` then `migrate` |
| `db` container is stopped | `make db-up` first, or `make setup` for bootstrap |
| Corrupt data or you need an empty volume | `make db-reset` — not `migrate` alone |
| `dotnet ef` / `dotnet-ef` not found | `make install-ef`, then retry |

Tune polling with `WAIT_FOR_DB_ATTEMPTS` and `WAIT_FOR_DB_INTERVAL` (see [environment-variables.md](environment-variables.md)). On failure, run **`make db-logs`** in a second terminal. VS Code: run migrations through the **setup** task or a terminal after **db-up**. See [database.md — Migrations](database.md#migrations), [day-2-workflows.md — After pulling latest changes](day-2-workflows.md#after-pulling-latest-changes), and [glossary.md](glossary.md).

### When should I run `make db-up`?

**`make db-up`** runs `docker compose up -d` for the SQL Server **`db`** service. It starts the container in the background and **does not** remove the Docker volume, so existing `Users` and `Address` rows stay on disk. It does **not** apply EF Core migrations — use **`make migrate`** or **`make setup`** when the schema may have changed.

| Situation | Prefer |
|-----------|--------|
| Daily development and the database was stopped with `make db-down` | `make db-up` — then `make run-api` |
| `make migrate` fails because the `db` service is not running | `make db-up` first, then `make migrate` |
| First clone and you need container plus schema | `make setup` (`db-up` + `migrate`) — not `db-up` alone on an empty volume |
| You need a fresh empty database | `make db-reset` — wipes the volume, then `make setup` |

After `make db-up`, wait for SQL Server to accept connections before `make migrate` or starting the API — `make migrate` polls via `wait-for-db.sh`; if startup is slow, run **`make db-logs`** in a second terminal. VS Code: **Terminal → Run Task… → db-up**. See [database.md — Start and stop](database.md#start-and-stop), [day-2-workflows.md — Daily development loop](day-2-workflows.md#daily-development-loop), [faq.md — setup vs db-up vs migrate](#what-is-the-difference-between-make-setup-make-db-up-and-make-migrate), and [glossary.md](glossary.md).

### When should I run `make db-down`?

**`make db-down`** runs `docker compose down` — it stops the SQL Server container but **keeps** the Docker volume, so `Users` and `Address` rows remain on disk until you run **`make db-reset`**.

| Situation | Prefer |
|-----------|---------|
| You are done developing for the day and want to free Docker CPU/RAM | `make db-down` |
| Container was stopped and you need the same data back | `make db-up` (does not re-run migrations unless schema changed — then `make migrate`) |
| You need an empty database or a fresh volume | `make db-reset` — not `db-down` alone |
| You only need to stop the API or front end | Close their terminals — `db-down` is optional |

Stop **`make run-api`** (or any tool with an open SQL connection) before `db-down` when possible; otherwise the API may log connection errors until you run `make db-up` again and restart the API. VS Code: **Terminal → Run Task… → db-down**. See [database.md — Start and stop](database.md#start-and-stop), [day-2-workflows.md — Reset local state](day-2-workflows.md#reset-local-state), and [glossary.md](glossary.md).

### When should I run `make db-logs`?

**`make db-logs`** runs `docker compose logs -f db` and streams SQL Server output until you press **Ctrl+C**. It does **not** stop the container or delete data.

| Situation | Prefer |
|-----------|---------|
| `make migrate` fails with connection, login, or timeout errors | `make db-logs` in a second terminal while `db` is up |
| `make status` shows the `db` service **starting** or unhealthy for a long time | `make db-logs` to watch startup and health-check messages |
| You changed `SA_PASSWORD` or ports in `docker-compose.yml` | `make db-logs` — confirm SQL Server started; align `appsettings.json` |
| You are done reading logs | **Ctrl+C** only — the container keeps running |

The `db` service must already be running (`make db-up` or `make setup`). If logs show unrecoverable corruption, use [`make db-reset`](#when-should-i-run-make-db-reset) instead of guessing. VS Code: **Terminal → Run Task… → db-logs**. See [database.md — Start and stop](database.md#start-and-stop), [README — Troubleshooting](../README.md#troubleshooting), and [glossary.md](glossary.md).

### When should I run `make run-api`?

**`make run-api`** starts the ASP.NET Core API with `dotnet run` in `UserManagementAPI/` and keeps the process in the **foreground** on **`http://localhost:5000`**. It does **not** start Docker, apply migrations, or open the Angular dev server.

| Situation | Prefer |
|-----------|--------|
| Day-to-day full-stack development | `make db-up` (or `make setup` when the schema may have changed), then `make run-api` in one terminal |
| Manual UI testing in the browser | `make run-api` before `make run-frontend` |
| `make health`, `make token`, `make verify`, or `make verify-api` | Running API (and usually SQL Server via `make setup` or `make db-up`) |
| You only need compile and unit tests | `make ci` or `make test-api` — no `run-api` |
| API-only back-end work | `make run-api` alone; pair with `make verify-api` or REST Client — see [day-2-workflows.md — API-only workflow](day-2-workflows.md#api-only-workflow) |

User CRUD and login hit SQL Server — ensure **`make migrate`** (or **`make setup`**) has run. Stop the process with **Ctrl+C** before `make db-down` when possible. Override the listen URL only when you change API configuration; shell scripts default to `http://localhost:5000` via `API_URL`. VS Code: **Terminal → Run Task… → run-api**, **Launch API** (F5), or attach with **Attach to API**. See [quick-start.md](quick-start.md), [vscode-setup.md](vscode-setup.md), and [glossary.md](glossary.md).

### When should I run `make run-frontend`?

**`make run-frontend`** starts the Angular 11 dev server via [`scripts/npm-front-end.sh`](../scripts/npm-front-end.sh) (`ng serve`) and keeps it in the **foreground** on **`http://localhost:4200`**. On Node 17+, the Makefile sets `NODE_OPTIONS=--openssl-legacy-provider` the same way as `make build-frontend` and `make lint-frontend`.

| Situation | Prefer |
|-----------|--------|
| You are changing UI, routing, or browser-side auth | `make run-frontend` after `make run-api` (API must be reachable at `environment.ts` `apiUrl`) |
| Full-stack `make verify` (default, not `verify-api`) | `make run-frontend` plus a running API |
| API-only or script changes | Skip — use `make verify-api` or `make token` without port `4200` |
| You only need front-end unit tests or lint | `make test-frontend` or `make lint-frontend` — no dev server |

The dev server proxies API calls to the back end you configured — mismatched ports or CORS usually mean the API is down or `apiUrl` is wrong. Sign in with the dev credentials (`admin` / `123456789`). Stop with **Ctrl+C**. VS Code: **Terminal → Run Task… → run-frontend**. See [manual-testing.md](manual-testing.md), [cors-configuration.md](cors-configuration.md), and [glossary.md](glossary.md).

### When should I run `make status`?

**`make status`** runs [`scripts/status.sh`](../scripts/status.sh) and prints a short report for the SQL Server container, API (`GET /health` liveness when possible), and Angular dev server. It **always exits `0`** — use it to see what appears to be up, not as a pass/fail gate before a pull request.

| Situation | Prefer |
|-----------|--------|
| You forgot whether `make run-api` or `make run-frontend` is still running | `make status` |
| Smoke tests fail and you need a quick three-layer snapshot | `make status` before `make health` or `make verify` |
| You need CI to pass on API liveness only | `make health` — fails with non-zero when `GET /health` is wrong |
| You need full runtime checks (JWT, login, users API, UI port) | `make verify` or `make verify-api` |

Unreachable HTTP endpoints can take up to about **10 seconds per probe** — see [Why can `make status` take several seconds when a service is stopped?](#why-can-make-status-take-several-seconds-when-a-service-is-stopped). Override URLs with `API_URL` and `FRONTEND_URL` (trailing slashes are normalized in `scripts/defaults.sh`). VS Code: **Terminal → Run Task… → status**. See [scripts.md — status.sh](scripts.md#statussh), [manual-testing.md](manual-testing.md), and [glossary.md](glossary.md).

### When should I run `make health`?

**`make health`** runs [`scripts/health.sh`](../scripts/health.sh) and enforces the same liveness contract as smoke scripts (`check_api_liveness` in `scripts/defaults.sh`): `GET /health` must return HTTP **`200`**, `Content-Type` starting with **`text/plain`**, and a body of exactly **`Healthy`**. It exits **non-zero** when any check fails. It does **not** require JWT, Docker, SQL Server, or the Angular dev server — only a reachable API process.

| Situation | Prefer |
|-----------|--------|
| You just started `make run-api` and want a fast pass/fail before longer smoke tests | `make health` |
| `make token` or `make verify` fails before login or protected-route checks | `make health` first — the same liveness rules apply |
| You only need to know whether the database container or front end is up | `make status` — informational, always exit `0` |
| You need JWT, login, users routes, or UI port checks | `make verify` or `make verify-api` after `make setup` |

Override the probe URL with `API_URL` (trailing slashes are stripped in `defaults.sh`). VS Code: **Terminal → Run Task… → health**. For degraded hosts that return HTTP `503` with body `Unhealthy`, see [api-responses.md — Health](api-responses.md#health-liveness). See [manual-testing.md](manual-testing.md), [scripts.md — health.sh](scripts.md#healthsh), and [glossary.md](glossary.md).

### `make ci` passes but `make verify` fails — why?

`make ci` builds the API and front end and runs headless front-end unit tests (same as GitHub Actions). It does **not** start Docker, the API, or the Angular dev server. Smoke checks need a running stack:

```bash
make setup
make run-api      # terminal 1
make run-frontend # terminal 2 (unless using make verify-api)
make verify
```

See [manual-testing.md](manual-testing.md) for the pre-PR checklist.

### What is the difference between `make health`, `make status`, and `make verify`?

| Command | Fails on error? | What it checks |
|---------|-----------------|----------------|
| `make health` | Yes | API liveness only: `GET /health` returns HTTP `200`, `Content-Type: text/plain`, and body exactly `Healthy` (no JWT, database, or front end). A failing health report returns `503` with body `Unhealthy` |
| `make status` | No (informational) | Whether the database container, API, and front end appear reachable (API row uses the same `GET /health` liveness contract as `make health` when possible, otherwise infers reachability from `401` on `GET /users`) |
| `make verify` | Yes | Full smoke test via `verify-stack.sh`: DB up, `GET /health`, JWT guard on list/get-by-id and mutating `/users` routes (including non-Bearer schemes), login validation, authenticated `GET /users`, `GET /users/99999` → `404` for a missing id, and front end (unless `SKIP_FRONTEND=1`). See [scripts.md — verify-stack.sh](scripts.md#verify-stacksh) for all 37 steps. |

Use `make health` when you only need to confirm the API process is listening (for example before `make token`). Use `status` for a quick snapshot of all three layers; use `verify` before opening a PR when runtime behavior changed. See [scripts.md](scripts.md).

`make token` also calls `GET /health` before login, so a failing `make health` usually means `make token` will fail with the same connectivity message.

### When should I run `make verify`?

**`make verify`** runs [`scripts/verify-stack.sh`](../scripts/verify-stack.sh) — **37 ordered runtime checks** across the SQL Server container, API liveness (`GET /health`), JWT guards on user routes, login validation, authenticated `GET /users`, a missing-id `404`, and Angular dev server reachability. The script **fails on the first check** that does not pass and exits non-zero.

| Situation | Prefer |
|-----------|--------|
| Before opening a PR when API routes, auth, database, scripts, or front-end API calls changed | `make setup`, `make run-api`, `make run-frontend`, then `make verify` |
| `make ci` is green but you touched runtime behavior | `make verify` — CI does not start Docker or dev servers |
| API, auth, or scripts only (no UI or port `4200`) | `make verify-api` — see [When should I run `make verify-api`?](#when-should-i-run-make-verify-api) |
| Documentation-only or compile-only changes | `make ci` — skip verify |
| You only need API liveness before `make token` | `make health` — not the full smoke script |

Requires Docker (`make setup` or `make db-up`), a running API (`make run-api`), and **`make run-frontend`** for the default target (or use **`make verify-api`** with `SKIP_FRONTEND=1`). VS Code: **Terminal → Run Task… → verify**. When verify fails after a green CI run, see [`make ci` passes but `make verify` fails — why?](#make-ci-passes-but-make-verify-fails--why). See [manual-testing.md](manual-testing.md), [scripts.md — verify-stack.sh](scripts.md#verify-stacksh), and [glossary.md](glossary.md).

### When should I run `make verify-api`?

**`make verify-api`** runs the same [`scripts/verify-stack.sh`](../scripts/verify-stack.sh) as **`make verify`**, but sets **`SKIP_FRONTEND=1`**, so the script skips the Angular dev server probe on port `4200`. You still get the SQL Server container check, API liveness (`GET /health`), JWT guards on user routes, login validation, authenticated `GET /users`, and the missing-id `404` check. The script **fails on the first check** that does not pass and exits non-zero.

| Situation | Prefer |
|-----------|--------|
| Before opening a PR when only the API, auth, database, or `scripts/` smoke paths changed | `make setup`, `make run-api`, then `make verify-api` — no `make run-frontend` |
| You are on the [API-only workflow](day-2-workflows.md#api-only-workflow) (REST Client or curl) | `make verify-api` after `make run-api` |
| Front-end templates, routing, or UI behavior changed | `make run-frontend` and **`make verify`** — see [When should I run `make verify`?](#when-should-i-run-make-verify) |
| Documentation-only or compile-only changes | `make ci` — skip smoke scripts |
| You only need a JWT or API liveness | `make token` or `make health` — not the full smoke script |

Requires Docker (`make setup` or `make db-up`) and a running API (`make run-api`). It does **not** require the Angular dev server. Equivalent to `SKIP_FRONTEND=1 make verify`. VS Code: **Terminal → Run Task… → verify-api**. When smoke tests fail after a green CI run, see [`make ci` passes but `make verify` fails — why?](#make-ci-passes-but-make-verify-fails--why). See [manual-testing.md](manual-testing.md), [scripts.md — verify-stack.sh](scripts.md#verify-stacksh), and [glossary.md](glossary.md).

`make ci` still does not replace `make verify-api` — CI does not start Docker or dev servers.

### Why can `make status` take several seconds when a service is stopped?

`status.sh` uses `curl --connect-timeout 2 --max-time 10` on each HTTP probe (API `GET /health`, fallback `GET /users`, and the Angular dev server). That matches `check_api_liveness` in `defaults.sh` and the login preflight in `get-token.sh`, so a hung or unreachable host does not block the report for the full default TCP timeout.

When the API and front end are both down, the script may wait up to about **10 seconds per probe** (often less when nothing is listening). The command always exits `0` — it is informational only. For a single API liveness check that fails fast with a non-zero exit, use `make health` instead. See [scripts.md — status.sh](scripts.md#statussh).

### When should I run `make token`?

**`make token`** runs [`scripts/get-token.sh`](../scripts/get-token.sh): the same `GET /health` liveness check as `make health`, then **`POST /api/v1/auth/login`** with the dev credentials from `scripts/defaults.sh` (overridable via `AUTH_USER` and `AUTH_PASSWORD`). On success it prints a JWT to **stdout** for curl, REST Client files, or shell variables such as `TOKEN=$(make token)`.

| Situation | Prefer |
|-----------|--------|
| You are calling protected `/api/v1/users` routes with curl or [`api-examples.http`](api-examples.http) | `make token` after `make run-api` |
| `make verify` or `make verify-api` fails on login | `make health` first, then `make token` to isolate auth |
| You need a fresh JWT after editing `JwtSecret` or waiting past token expiry | `make token` — default lifetime is seven days |
| You only need to know whether the API process is up | `make health` — no login |
| You need the full smoke script | `make verify` or `make verify-api` — not `make token` alone |

Requires a running API (`make run-api`). It does **not** need Docker, SQL Server, or the Angular dev server for login itself, but user CRUD smoke tests still need the database. Override the base URL with `API_URL` (trailing slashes are normalized in `defaults.sh`). VS Code: **Terminal → Run Task… → token**. For failures, see [Why does `make token` or `get-token.sh` fail?](#why-does-make-token-or-get-tokensh-fail). See [scripts.md — get-token.sh](scripts.md#get-tokensh), [manual-testing.md](manual-testing.md), and [glossary.md](glossary.md).

### Why does `make token` or `get-token.sh` fail?

`make token` runs [`scripts/get-token.sh`](../scripts/get-token.sh), which checks API liveness (`GET /health` with the plain-text `Healthy` contract) before `POST /api/v1/auth/login`. Common failures:

| Message or symptom | Likely cause | What to try |
|--------------------|--------------|-------------|
| Same error as `make health` | API not running, wrong `API_URL`, or unhealthy host | `make run-api`, set `API_URL` if needed, run `make health` |
| `FAIL: Login returned HTTP 401` | Wrong dev credentials (comparison is case-sensitive) | Use `admin` / `123456789`, or set `AUTH_USER` and `AUTH_PASSWORD` to match `AuthService`; see [Is the development login case-sensitive?](#is-the-development-login-case-sensitive) |
| `FAIL: Could not reach … after GET /health succeeded` | Login `POST` timed out or the connection dropped | Confirm the API is still listening on `API_URL`; retry |
| `FAIL: Login succeeded but no token was found` | Unexpected login response body | Compare with [api-responses.md](api-responses.md); ensure nothing else is bound to the same host port |

The script prints stderr hints on `401`. For variables and inline usage, run `./scripts/get-token.sh --help` or see [scripts.md — get-token.sh](scripts.md#get-tokensh).

### Does HTTP `200` on `/health` mean the smoke scripts will pass?

Not always. `make health`, `make token`, and `verify-stack.sh` share the stricter contract in `scripts/defaults.sh` (`check_api_liveness`): HTTP `200`, `Content-Type` starting with `text/plain`, and a body of exactly `Healthy`. A quick status-code-only curl can return `200` while still failing those checks if the body or content type differs. Use `make health` or `curl -s http://localhost:5000/health` and confirm the body is `Healthy`. See [api-responses.md — Health](api-responses.md#health-liveness).

### Why does `make db-up` fail with `docker compose` not found?

This repository requires **Docker Compose V2** (`docker compose` as a Docker CLI plugin). The legacy standalone `docker-compose` binary is not used by the Makefile or scripts under `scripts/`.

Install Docker Desktop (includes the plugin) or the `docker-compose-plugin` package on Linux. Verify with:

```bash
docker compose version
make check-deps
```

See [scripts.md — check-deps.sh](scripts.md#check-depssh) and [README — Prerequisites](../README.md#prerequisites).

### Why does `make migrate` fail with a connection error right after `docker compose up`?

SQL Server inside the `db` container needs time to accept TCP connections. `make migrate` runs [`wait-for-db.sh`](../scripts/wait-for-db.sh) first so EF Core does not run until Docker reports the service as **healthy** (or **running** when no health check is defined). It then retries `dotnet ef database update` up to three times, **5 seconds** apart, if the connection still fails briefly after the container is healthy.

If migration still fails:

1. Confirm the container is up: `docker compose ps` or `make status` (starting **health** means keep waiting).
2. Follow logs: `make db-logs`.
3. Retry from the repository root: `make migrate`.
4. On a slow host or first Docker pull, [`wait-for-db.sh`](../scripts/wait-for-db.sh) may time out before SQL Server is ready. Increase the poll budget and retry:
   ```bash
   WAIT_FOR_DB_INTERVAL=10 WAIT_FOR_DB_ATTEMPTS=36 make migrate
   ```
   Defaults and other overrides: [environment-variables.md — Shell script variables](environment-variables.md#shell-script-variables).

For manual `dotnet ef database update`, wait until the container is healthy — see [database.md](database.md) and [README — Troubleshooting](../README.md#troubleshooting).

## Authentication and users

### What is the difference between `userName`, `loginName`, and `username`?

These names appear in different layers and mean different things:

| Name | Layer | Meaning |
|------|-------|---------|
| `userName` | Login API (`Credentials.cs`) | Field on `POST /auth/login` — the hardcoded dev login name (`admin`) |
| `username` | Angular login/register forms | Legacy tutorial spelling; login works because ASP.NET Core binding is case-insensitive |
| `loginName` | User CRUD API (`UserResource`) | Unique identifier for a **user record** in SQL Server — not the login account |

The user editor uses `loginName` and `displayName` directly. The register form still shows legacy tutorial labels (`username`, `firstName`, `lastName`) in the UI, but `RegisterComponent.onSubmit()` maps them to `loginName` and `displayName` before calling the API. The TypeScript `User` model in `models/user.ts` still reflects the tutorial shape. See [front-end-models.md](front-end-models.md) and [domain-model.md](domain-model.md).

### Why does `/account/register` redirect to login?

The register form creates a user record through `POST /api/v1/users`, which requires a JWT. `RegisterComponent` redirects to `/account/login` on init when `AccountService.isLoggedIn()` returns false, so visitors without a session never see the form. Log in with the [default credentials](../README.md#default-login) first, then open register again. See [front-end-login-register.md](front-end-login-register.md#unauthenticated-access).

### Why does register send me to the user list after success?

The register form creates a user record while you are already logged in. On success, `RegisterComponent` navigates to `/users` so you can confirm the new row in the list. Your JWT session is unchanged — you do not need to sign in again. For the full submit flow, see [front-end-login-register.md](front-end-login-register.md#submit-flow).

### Why does the register page return `401`?

`POST /api/v1/users` requires a JWT. The register form is **not** public sign-up — log in with the [default credentials](../README.md#default-login) (`admin` / `123456789`) first. See [Authentication vs user data](../README.md#authentication-vs-user-data).

### Where are the default login credentials defined?

The development login pair is centralized in code and mirrored in scripts:

| Location | What to change |
|----------|----------------|
| `UserManagementAPI/UserManagement.API/Services/AuthService.cs` | `AuthService.DevUserName` and `AuthService.DevPassword` — the values `Login()` compares against |
| `scripts/defaults.sh` | `AUTH_USER` and `AUTH_PASSWORD` defaults used by `get-token.sh`, `verify-stack.sh`, and `make token` |
| [`docs/api-examples.http`](api-examples.http) | REST Client variables `@userName` and `@password` at the top of the file |

API unit and integration tests reference `AuthService` constants so credential changes stay in one place. `DevCredentialsSyncTests` fails CI when `scripts/defaults.sh`, the README [default login](../README.md#default-login) table, [quick-start.md](quick-start.md), [onboarding.md](onboarding.md), [day-2-workflows.md](day-2-workflows.md), this FAQ’s inline `admin` / password pair, [environment-variables.md](environment-variables.md) (`AUTH_USER` / `AUTH_PASSWORD` defaults and the hardcoded login row), [manual-testing.md](manual-testing.md) (UI walkthrough login row), [front-end-login-register.md](front-end-login-register.md) (login page default-credentials sentence and manual-testing login step), [front-end-users.md](front-end-users.md) (manual-testing login step), [scripts.md](scripts.md) (get-token default credentials sentence), [glossary.md](glossary.md) (login credentials definition), [client-server-auth.md](client-server-auth.md) (login vs user records table row), [domain-model.md](domain-model.md) (login credentials row), [api-jwt-authentication.md](api-jwt-authentication.md) (hardcoded login sentence), [technology-stack.md](technology-stack.md) (login credentials table row), or [`api-examples.http`](api-examples.http) drifts from `AuthService.DevUserName` / `DevPassword`. After editing `defaults.sh` or the docs, no rebuild is required; after editing `AuthService`, restart the API.

### Is the development login case-sensitive?

Yes. `AuthService.Login` compares `userName` and `password` to `DevUserName` and `DevPassword` with ordinal (case-sensitive) equality. `Admin` instead of `admin`, or an extra character on the password, returns `401 Unauthorized` like any other wrong credential. See [api-services.md — AuthService](api-services.md#authservice) and `Login_DevCredentials_AreCaseSensitive` in `AuthServiceTests`.

### I created a user — why can't I log in with that account?

Login and user records are separate in this sample:

- **Login** is hardcoded in `AuthService` (`admin` / `123456789`).
- **User CRUD** stores profiles in SQL Server.

Creating a user through the API or UI does not create a login account. To add real credential-based auth, wire `AuthService.Login` to validate against stored users or an identity provider.

### Should I remove the fake backend?

It is already removed from `AppModule`. The app calls the ASP.NET Core API exclusively. If you cloned an older version or still see tutorial tokens (`fake-jwt-token`) in DevTools, clear browser local storage for `http://localhost:4200`. The legacy interceptor source remains in `helpers/fake-backend.ts` for reference — see [fake-backend.md](fake-backend.md).

### The Angular app shows a blank page on load — what happened?

If `localStorage` contains a **corrupted** `user` entry (for example after manual edits in DevTools), older builds could fail during `AccountService` construction. The service now removes invalid JSON, non-object values, and objects missing a non-empty `token`, then starts logged out. If the UI is still blank, clear site data for `http://localhost:4200` and reload. See [account-service.md](account-service.md).

### Why am I redirected to login even though `localStorage` has a `user` entry?

`AuthGuard`, `JwtInterceptor`, and `AccountService` all require a **non-empty JWT string** on the stored session. A `user` object with a missing or empty `token` is treated as logged out: the guard redirects to `/account/login`, the JWT interceptor skips the `Authorization` header, and startup validation clears the entry from `localStorage`. Log in again or remove the stale `user` key in DevTools → Application → Local Storage. See [front-end-auth.md](front-end-auth.md) and [angular-routing.md](angular-routing.md).

### What is the `returnUrl` query parameter on the login page?

When you open a protected route (for example `/users` or `/users/add`) without a JWT, `AuthGuard` sends you to `/account/login?returnUrl=<attempted path>`. After a successful login, `LoginComponent` reads that query parameter and navigates there; if it is missing, you land on `/`. Visiting an unknown URL hits the wildcard redirect to `/`, which can set `returnUrl=/`. If you are already signed in, `LoginComponent` skips the form and navigates to `returnUrl` (or `/`) on init. See [angular-routing.md](angular-routing.md) and [front-end-login-register.md](front-end-login-register.md#returnurl-behavior).

### Why does `GET /api/v1/users` return `401` without a token?

That is expected. Protected routes require `Authorization: Bearer <token>`. A `401` without a token means the API is up and JWT protection is working. Log in via `POST /api/v1/auth/login` or run `make token`.

### Why does `GET /api/v1/users` return `401` when I send `Authorization: Bearer`?

The header must carry a **valid** JWT, not merely the `Bearer` scheme. The API returns `401` when the token is missing from the header (`Authorization: Bearer` with no credential), whitespace-only, malformed, signed with the wrong key, or past its `exp` claim (default lifetime is seven days — see `JwtHelper.cs`). Paste an arbitrary string, a token from another environment with a different `JwtSecret`, or an old token from a previous clone and you will see the same behavior as a missing header. Integration tests cover missing, invalid, empty, whitespace-only, expired, and wrong-signing-key bearer values in `ApiIntegrationTests.cs`; try the invalid-, empty-, or whitespace-only-token requests in [`api-examples.http`](api-examples.http). Log in again via `POST /api/v1/auth/login` or run `make token` to obtain a fresh token.

### Why can I open protected pages but API calls fail with "session expired"?

`AccountService.isLoggedIn()` only checks that `localStorage.user.token` is a **non-empty string**. It does **not** decode the JWT or validate expiry. `AuthGuard` and `JwtInterceptor` use the same rule, so an expired token still unlocks routes and attaches the `Authorization` header until the API rejects it.

When a logged-in session receives `401` or `403`, `ErrorInterceptor` calls `logout()`, shows *Your session has expired. Please log in again.*, and redirects to `/account/login`. Tokens last **7 days** by default (see `JwtHelper.cs`). Log in again or run `make token` for curl testing. See [client-server-auth.md](client-server-auth.md) and [front-end-interceptors.md](front-end-interceptors.md).

## API behavior

### Where are API request and response DTOs defined?

JSON shapes for `/api/v1` live under `UserManagement.API/Resources/` as `Credentials`, `Claims`, `UserResource`, and `AddressResource`. Each public property uses Newtonsoft.Json `[JsonProperty("camelCaseName")]` so wire names stay explicit and stable for the Angular app and [`api-examples.http`](api-examples.http). Controllers accept and return these DTOs; AutoMapper maps domain entities at the HTTP boundary. See [api-resources.md](api-resources.md) for validation attributes and field tables, plus [api-responses.md](api-responses.md) and [domain-model.md](domain-model.md) for example bodies and persistence mapping.

### Where is AutoMapper configured and when is it used?

Mapping profiles live in `UserManagementAPI/UserManagement.API/Mapper/DomainToResourceMappingProfile.cs`. `Startup` registers AutoMapper via `AddAutoMapper`, and controllers (for example `UsersController`) inject `IMapper` to convert between domain entities (`User`, `Address`) and JSON DTOs (`UserResource`, `AddressResource`) at the HTTP boundary — services and repositories stay on entities only. See [automapper-mapping.md](automapper-mapping.md), [api-request-flow.md](api-request-flow.md), and [code-map.md](code-map.md).

### What does `GET /api/v1/users/{id}` return for a missing user?

`404 Not Found` with an empty body. The controller checks for a missing record before mapping the result. See [api-errors.md](api-errors.md) for other edge cases.

### Why does creating a user with a duplicate `loginName` fail?

`Users.LoginName` has a unique database constraint. Duplicate create or update requests return `409 Conflict` with a clear message. See [api-errors.md](api-errors.md).

### Why does login or user create/update return `400` for whitespace-only strings?

Required string fields are validated with `[Required]`, `[MinLength(1)]`, and `[NotWhiteSpace]` on `Credentials` (login) and `UserResource` (user CRUD). Values such as `"   "` or `"\t"` fail before business logic runs, with ASP.NET Core validation problem details in the response body. Trim inputs on the client or send non-blank strings. Reproduce with the `400` examples in [`api-examples.http`](api-examples.http). See [api-errors.md](api-errors.md), [coding-standards.md](coding-standards.md#api-input-validation), and [glossary.md](glossary.md).

## Front-end behavior

### Why does delete ask for confirmation in the browser?

The user list uses the native `window.confirm` dialog before calling `DELETE /api/v1/users/{id}`. The message names the row's `displayName`, falls back to `loginName`, or shows *this user* when both are empty. Canceling leaves the row unchanged; confirming shows a spinner on the Delete button until the API responds. See [front-end-users.md](front-end-users.md#delete-flow) and [manual-testing.md](manual-testing.md#3-manual-ui-walkthrough).

## Security

For vulnerability reporting, the known-limitations table, safe local use, and how to change dev login defaults without breaking CI sync guards, see [SECURITY.md](../SECURITY.md).

### Is this project safe to deploy?

No, not as-is. It uses hardcoded credentials, a sample JWT secret, permissive CORS, and HTTP-friendly JWT settings. It is intended for **localhost learning only**. See [SECURITY.md](../SECURITY.md) before exposing it beyond your machine.

## Related docs

- [CONTRIBUTING.md](../CONTRIBUTING.md) — local workflow, verification commands, and pull request expectations
- [day-2-workflows.md](day-2-workflows.md) — daily dev loop, after `git pull`, API-only work, and local resets
- [quick-start.md](quick-start.md) — install, run, verify
- [manual-testing.md](manual-testing.md) — pre-PR checklist
- [scripts.md](scripts.md) — shell scripts and Makefile targets
- [environment-variables.md](environment-variables.md) — configuration reference
- [automapper-mapping.md](automapper-mapping.md) — entity ↔ DTO mapping with AutoMapper
- [api-resources.md](api-resources.md) — DTO classes, validation attributes, and JSON property names
- [code-map.md](code-map.md) — where to change API, auth, schema, and UI
- [glossary.md](glossary.md) — JWT, `loginName` vs `userName`, layers, Makefile sync guards, and local-dev commands
- [improvement-ideas.md](improvement-ideas.md) — intentional gaps and good first contribution tasks
- [SECURITY.md](../SECURITY.md) — sample-app security policy, known limitations, and documentation sync guards
- [../AGENTS.md](../AGENTS.md) — guidance for automated and AI-assisted contributors
- [front-end-models.md](front-end-models.md) — Angular form fields vs API JSON
