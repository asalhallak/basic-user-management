# CI and local builds

How GitHub Actions verifies changes and how to run the same checks on your machine. For day-to-day setup, see [quick-start.md](quick-start.md). For pull request expectations, see [CONTRIBUTING.md](../CONTRIBUTING.md). For when to run `make ci`, `make test`, and the other Makefile targets in the tables below, see [faq.md](faq.md).

## What CI runs

On every push and pull request to `main`, [`.github/workflows/ci.yml`](../.github/workflows/ci.yml) runs four build steps:

| Step | Command | Purpose |
|------|---------|---------|
| Build API | `dotnet restore` + `dotnet build --no-restore` | Compile the .NET solution |
| Test API | `dotnet test --no-build` | xUnit: controllers, services, `JwtHelper`, `NotWhiteSpaceAttribute`, HTTP integration tests with in-memory EF Core, plus documentation sync guards (`DevCredentialsSyncTests`, `HealthLivenessSyncTests`, `VerifyStackSyncTests`, `VsCodeTasksSyncTests`, `MakefileSyncTests`) |
| Build front end | `npm ci` + `npm run build` | Production Angular build |
| Test front end | `npm test -- --watch=false --browsers=ChromeHeadless` | Run Karma/Jasmine unit tests (`extractHttpErrorMessage`, `JwtInterceptor`, `ErrorInterceptor`, `AuthGuard`, `AppComponent`, auth and users `LayoutComponent`, `HomeComponent`, `LoginComponent`, `RegisterComponent`, `AddEditComponent`, `ListComponent`, `AlertComponent`, `AlertService`, `AccountService.isLoggedIn`, `AccountService.login`, `AccountService.logout`, `AccountService.register`, `AccountService.update`, `AccountService.getById`, `AccountService.getAll`, and `AccountService.delete`) |

The workflow uses **.NET SDK 3.1.x** and **Node.js 16** (matching [`.nvmrc`](../.nvmrc)).

### Workflow concurrency

CI uses a single concurrency group per ref (`${{ github.workflow }}-${{ github.ref }}` in [`.github/workflows/ci.yml`](../.github/workflows/ci.yml)) with `cancel-in-progress: true`. When you push new commits to an open pull request (or to `main`), any still-running build for that ref is cancelled so only the latest commit is verified. This avoids queueing redundant runs during rapid iteration; a cancelled run is not a test failure. See [faq.md — Why did GitHub Actions cancel my CI run?](faq.md#why-did-github-actions-cancel-my-ci-run).

### Documentation sync guards

`dotnet test` also runs xUnit guards that fail CI when dev login defaults, `GET /health` liveness strings, `verify-stack.sh` step counts, VS Code task labels, or Makefile targets drift between API code, shell scripts, editor config, and docs. If you only change README credentials or Makefile shortcut tables, `scripts/defaults.sh`, `HealthLiveness`, smoke-script steps, or [`.vscode/tasks.json`](../.vscode/tasks.json), run `make test-api` and update every guarded file listed in [solution-structure.md — UserManagement.API.Tests](solution-structure.md#usermanagementapitests).

### GitHub Actions runner image

CI pins `runs-on: ubuntu-22.04` instead of `ubuntu-latest`. Newer runner images (for example Ubuntu 26.04) can break the .NET Core 3.1 test host with missing ICU libraries even when `dotnet build` succeeds. Pinning the image keeps PR checks stable until the solution targets a supported LTS .NET release.

### .NET Core 3.1 and OpenSSL on Ubuntu

GitHub Actions runners use Ubuntu 22.04+, which ships OpenSSL 3.x. The .NET Core 3.1 test host still depends on **libssl1.1**, so CI installs it before `dotnet test`:

```yaml
# .github/workflows/ci.yml (excerpt)
- name: Install libssl1.1 for .NET Core 3.1 test host
  run: |
    sudo apt-get update
    sudo apt-get install -y wget
    wget -q http://archive.ubuntu.com/ubuntu/pool/main/o/openssl/libssl1.1_1.1.1f-1ubuntu2_amd64.deb
    sudo dpkg -i libssl1.1_1.1.1f-1ubuntu2_amd64.deb
```

If `make test-api` or `dotnet test` fails locally on Ubuntu 22.04+ with a missing `libssl.so.1.1` or similar OpenSSL error, install the same package (or run tests in a container/VM with libssl1.1 available). Upgrading the solution to a newer .NET target would remove this dependency long term.

## What CI does not run

CI does **not**:

- Start Docker or SQL Server
- Apply EF Core migrations
- Run `make verify` or other runtime smoke checks
- Run `make lint-frontend` / TSLint (run locally when you change Angular TypeScript or templates)
- Run integration tests against a live SQL Server database (in-memory HTTP integration tests run via `dotnet test`)

A green CI badge means the solution builds; it does not prove the stack runs end-to-end.

## Local equivalents

| Goal | Command | Notes |
|------|---------|-------|
| List Makefile targets | `make help` | Prints each `##`-documented target — see [faq.md](faq.md#when-should-i-run-make-help) |
| Verify prerequisites | `make check-deps` | Docker (Compose V2), .NET, Node.js, npm, curl — see [faq.md](faq.md#when-should-i-run-make-check-deps) |
| Match CI exactly | `make ci` | Uses `npm ci` (clean install from lockfile) — see [faq.md](faq.md#when-should-i-run-make-ci) |
| Install dependencies | `make install` | `npm install`, `dotnet restore`, and `install-ef` after clone or lockfile changes — see [faq.md](faq.md#when-should-i-run-make-install) |
| EF global tool only | `make install-ef` | When `check-deps` warns `dotnet-ef` is missing or `make migrate` cannot find `dotnet ef` — see [faq.md](faq.md#when-should-i-run-make-install-ef) |
| First-time database bootstrap | `make setup` | `make db-up` then `make migrate` — see [faq.md](faq.md#when-should-i-run-make-setup) |
| Start SQL Server container | `make db-up` | `docker compose up -d` for `db`; does not run migrations — see [faq.md](faq.md#when-should-i-run-make-db-up) |
| Apply EF Core migrations | `make migrate` | After `git pull` when `Migrations/` changed; `db` must be up — see [faq.md](faq.md#when-should-i-run-make-migrate) |
| Stop SQL Server container | `make db-down` | `docker compose down`; volume and data are preserved — see [faq.md](faq.md#when-should-i-run-make-db-down) |
| Follow SQL Server container logs | `make db-logs` | Stream `db` logs until **Ctrl+C**; useful when `make migrate` fails — see [faq.md](faq.md#when-should-i-run-make-db-logs) |
| Wipe database volume and re-bootstrap | `make db-reset` | `docker compose down -v` then `make setup` — see [faq.md](faq.md#when-should-i-run-make-db-reset) |
| Run API dev server | `make run-api` | Foreground on port `5000`; pair with `make setup` / `make db-up` for database-backed routes — see [faq.md](faq.md#when-should-i-run-make-run-api) |
| Run Angular dev server | `make run-frontend` | Foreground on port `4200`; needs reachable API for UI auth — see [faq.md](faq.md#when-should-i-run-make-run-frontend) |
| Running services snapshot | `make status` | Informational Docker/API/front-end report (always exit `0`) — see [faq.md](faq.md#when-should-i-run-make-status) |
| API liveness only | `make health` | Strict `GET /health` contract; fails fast with non-zero exit — see [faq.md](faq.md#when-should-i-run-make-health) |
| JWT for curl or REST Client | `make token` | Health check then dev login; prints token on stdout — see [faq.md](faq.md#when-should-i-run-make-token) |
| Quick local build | `make build` | Uses existing `node_modules`; faster for iterative work — see [faq.md](faq.md#when-should-i-run-make-build) |
| API compile only | `make build-api` | .NET solution only — see [faq.md](faq.md#when-should-i-run-make-build-api-or-make-build-frontend) |
| Front-end production build | `make build-frontend` | Angular `dist/` output — see [faq.md](faq.md#when-should-i-run-make-build-api-or-make-build-frontend) |
| All unit tests | `make test` | Runs `test-api` then `test-frontend` (run after `make build`) — see [faq.md](faq.md#when-should-i-run-make-test) |
| API unit tests | `make test-api` | Same xUnit run as CI, including documentation sync guards (run after `make build-api`) — see [faq.md](faq.md#when-should-i-run-make-test-api) |
| Front-end unit tests | `make test-frontend` | Headless Karma run; same command as CI — see [faq.md](faq.md#when-should-i-run-make-test-frontend) |
| Front-end lint | `make lint-frontend` | TSLint via `scripts/npm-front-end.sh run lint`; not run in CI — see [faq.md](faq.md#when-should-i-run-make-lint-frontend) |
| Remove build artifacts | `make clean` | Deletes `bin`/`obj` and `front-end/dist` — see [faq.md](faq.md#when-should-i-run-make-clean) |
| Full runtime smoke check | `make verify` | `verify-stack.sh` (37 checks through JWT, login, authenticated users, missing-id `404`; requires Docker, running API, and Angular dev server). See [faq.md](faq.md#when-should-i-run-make-verify). Step list: [scripts.md — verify-stack.sh](scripts.md#verify-stacksh) |
| API-only smoke check | `make verify-api` | Same script with `SKIP_FRONTEND=1` (skips port `4200`). See [faq.md](faq.md#when-should-i-run-make-verify-api) |

```bash
# Minimum before opening a PR (same as CI)
make ci
```

When your change affects runtime behavior (API routes, auth, database, front-end API calls), also run:

```bash
make setup
make run-api       # terminal 1
make run-frontend  # terminal 2
make verify        # terminal 3
```

## CI vs local build differences

| | CI (`make ci`) | Local dev (`make build`) |
|--|----------------|--------------------------|
| npm install | `npm ci` (strict lockfile) | `npm install` assumed already done |
| Database | Not used | Optional for compile; required for `make verify` |
| Node version | 16 (workflow) | Should match `.nvmrc` (16 recommended) |

If CI passes locally with `make ci` but `make build` fails, run `npm ci` in `front-end/` to sync dependencies with the lockfile.

## Common CI failures

| Symptom | Likely cause | Fix |
|---------|--------------|-----|
| GitHub Actions status **cancelled** on a PR or `main` push | `cancel-in-progress` stopped an older run when a newer commit was pushed | Wait for the latest workflow run; this is not a test failure — see [faq.md — Why did GitHub Actions cancel my CI run?](faq.md#why-did-github-actions-cancel-my-ci-run) and [Workflow concurrency](#workflow-concurrency) above |
| `dotnet build` errors | API compile or package issues | Run `make build-api` locally and fix reported errors |
| `DevCredentialsSyncTests`, `HealthLivenessSyncTests`, `VerifyStackSyncTests`, `VsCodeTasksSyncTests`, or `MakefileSyncTests` fails | Doc, script, task, or Makefile text out of sync with `AuthService`, `HealthLiveness`, `verify-stack.sh`, `.vscode/tasks.json`, or the README Makefile shortcuts table | Update all guarded paths cited in the test failure and [solution-structure.md — UserManagement.API.Tests](solution-structure.md#usermanagementapitests) |
| `dotnet test` fails with `libssl.so.1.1` / OpenSSL errors on Ubuntu 22.04+ | .NET Core 3.1 test host needs libssl1.1 | Install libssl1.1 as in [`.github/workflows/ci.yml`](../.github/workflows/ci.yml), or run tests on a machine with the library available |
| `npm ci` fails | `package-lock.json` out of sync with `package.json` | Run `npm install` in `front-end/` and commit the updated lockfile |
| `npm run build` fails with OpenSSL / `ERR_OSSL_EVP_UNSUPPORTED` | Node.js 17+ locally | Use Node 16 (`nvm use`), or `make build-frontend` / `make ci` (they call [`npm-front-end.sh`](../scripts/npm-front-end.sh)), or `NODE_OPTIONS=--openssl-legacy-provider npm run build` in `front-end/` |
| CI green but app broken at runtime | CI does not smoke-test | Run `make verify` after starting the stack |

## Workflow diagram

```mermaid
flowchart LR
    subgraph ci [GitHub Actions CI]
        LibSsl[install libssl1.1]
        Restore[dotnet restore]
        BuildApi[dotnet build]
        TestApi[dotnet test]
        LibSsl --> Restore
        NpmCi[npm ci]
        BuildFe[npm run build]
        TestFe[npm test headless]
        Restore --> BuildApi
        BuildApi --> TestApi
        NpmCi --> BuildFe
        BuildFe --> TestFe
    end

    subgraph local [Optional local checks]
        Setup[make setup]
        RunApi[make run-api]
        RunFe[make run-frontend]
        Verify[make verify]
        Setup --> RunApi
        RunApi --> Verify
        RunFe --> Verify
    end

    ci -->|merge when green| main[main branch]
    local -->|before PR when behavior changed| main
```

## Related docs

- [faq.md](faq.md) — when to run `make ci`, `make test`, `make test-api`, `make test-frontend`, and `make lint-frontend`
- [faq.md — Why did GitHub Actions cancel my CI run?](faq.md#why-did-github-actions-cancel-my-ci-run)
- [faq.md — What is the difference between `make build` and `make ci`?](faq.md#what-is-the-difference-between-make-build-and-make-ci)
- [CONTRIBUTING.md](../CONTRIBUTING.md) — pull request checklist
- [README — Continuous integration](../README.md#continuous-integration)
- [README — Testing](../README.md#testing) — unit test scope and documentation sync guards
- [quick-start.md](quick-start.md) — install, run, and verify the stack
- [README — Troubleshooting](../README.md#troubleshooting) — OpenSSL and migration issues
