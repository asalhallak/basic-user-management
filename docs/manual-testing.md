# Manual testing checklist

A short pre-pull-request checklist for verifying changes locally. CI builds the API and front end and runs API and front-end unit tests (see [ci-and-builds.md](ci-and-builds.md)); runtime smoke checks are your responsibility.

## Quick reference

| Goal | Command | Requires |
|------|---------|----------|
| API liveness only | `make health` | Running API |
| Compile like CI | `make ci` | .NET SDK, Node.js 16 |
| All unit tests | `make test` | .NET SDK, Node.js 16 (run after `make build`) |
| API unit tests | `make test-api` | .NET SDK (run after `make build-api`) |
| Front-end unit tests | `make test-frontend` | Node.js 16 (or `NODE_OPTIONS=--openssl-legacy-provider` on Node 17+) |
| Front-end lint | `make lint-frontend` | Node.js 16 (`npm install` in `front-end/`); on Node 17+ the target sets `NODE_OPTIONS` via `scripts/npm-front-end.sh` |
| See what is running | `make status` | Docker (for DB row) |
| Full stack smoke test | `make verify` | Docker, running API, Angular dev server (`verify-stack.sh` — [37 steps](scripts.md#verify-stacksh), including missing-id `404`) |
| API-only smoke test | `make verify-api` | Docker, running API (`SKIP_FRONTEND=1`; same script, no port `4200` check) |
| Get a JWT for curl | `make token` | Running API (`GET /health` liveness before login) |

When to run each command above: [faq.md — `make ci`](faq.md#when-should-i-run-make-ci), [`make test`](faq.md#when-should-i-run-make-test), [`make test-api`](faq.md#when-should-i-run-make-test-api), [`make test-frontend`](faq.md#when-should-i-run-make-test-frontend), [`make lint-frontend`](faq.md#when-should-i-run-make-lint-frontend), [`make status`](faq.md#when-should-i-run-make-status), [`make health`](faq.md#when-should-i-run-make-health), [`make verify`](faq.md#when-should-i-run-make-verify), [`make verify-api`](faq.md#when-should-i-run-make-verify-api), and [`make token`](faq.md#when-should-i-run-make-token).

## Pre-PR checklist

Copy this into your pull request description when you changed runtime behavior:

- [ ] `make ci` passes (minimum for every PR)
- [ ] `make setup` succeeds on a clean database (when migrations or Docker config changed)
- [ ] `make health` then `make verify` or `make verify-api` passes (when API, auth, or scripts changed)
- [ ] Manual UI walkthrough completed (when front-end or auth flow changed)
- [ ] Accessibility spot checks completed (when templates, labels, or loading states changed — see [section 3.1](#31-accessibility-spot-checks-optional))
- [ ] README, `docs/`, or CONTRIBUTING updated (when setup or workflow changed)
- [ ] Guarded docs and scripts updated in sync (when dev login defaults, `GET /health` liveness strings, or `verify-stack.sh` steps changed — see [Documentation sync guards](#documentation-sync-guards))

## 1. Build verification

From the repository root:

```bash
make ci
```

This matches [GitHub Actions CI](../.github/workflows/ci.yml): `dotnet restore`, `dotnet build`, `dotnet test`, then `npm ci`, production Angular build, and headless `npm test`. No database or dev servers required. See [faq.md — `make ci`](faq.md#when-should-i-run-make-ci) and [`make test`](faq.md#when-should-i-run-make-test) vs [`make test-api`](faq.md#when-should-i-run-make-test-api) / [`make test-frontend`](faq.md#when-should-i-run-make-test-frontend).

For faster iterative builds during development, `make build` is fine — [faq.md — `make build`](faq.md#when-should-i-run-make-build); run `make ci` before opening the PR.

### Documentation sync guards

`make ci` and `make test-api` run xUnit tests that fail when documentation, shell scripts, and API constants drift apart:

| Test | Guards |
|------|--------|
| `DevCredentialsSyncTests` | `AuthService.DevUserName` / `DevPassword` vs `scripts/defaults.sh`, README and docs that repeat the dev login pair |
| `HealthLivenessSyncTests` | `HealthLiveness` response bodies and `Content-Type` vs `scripts/defaults.sh` and related doc tables |
| `VerifyStackSyncTests` | Step count and descriptions in `scripts/verify-stack.sh` vs README, FAQ, and scripts reference |
| `VsCodeTasksSyncTests` | Every `label` in `.vscode/tasks.json` vs the task table in `docs/vscode-setup.md` (and glossary sync note) |
| `MakefileSyncTests` | Every `##`-documented target in the root `Makefile` vs the table in README [Makefile shortcuts](../README.md#makefile-shortcuts) (and glossary sync note) |

When you change credentials, health liveness constants, smoke-script behavior, or VS Code tasks, update every path listed in the failing test output and in [solution-structure.md — UserManagement.API.Tests](solution-structure.md#usermanagementapitests). Troubleshooting: [ci-and-builds.md — Documentation sync guards](ci-and-builds.md#documentation-sync-guards).

## 2. Runtime smoke tests

Start the stack:

```bash
make setup        # first time or after db-reset
make run-api      # terminal 1
make run-frontend # terminal 2 (skip for API-only changes)
```

When to run those targets: [faq.md — `make setup`](faq.md#when-should-i-run-make-setup), [`make run-api`](faq.md#when-should-i-run-make-run-api), and [`make run-frontend`](faq.md#when-should-i-run-make-run-frontend).

Check status, confirm API liveness, then run automated smoke checks:

```bash
make status
make health       # fails fast if GET /health is not Healthy
make verify       # or: make verify-api
```

`make verify` confirms the database container is up, `GET /health` returns `200`, the API returns `401` without a token on `GET /users` and `GET /users/{id}`, with an invalid Bearer credential on `GET /users/{id}` and on `GET /users`, with an empty or whitespace-only Bearer credential or a `Basic` authorization scheme on both `GET /users/{id}` and `GET /users`, and on `POST` / `PUT` / `DELETE` on `/users` without a JWT or with an invalid, empty, or whitespace-only Bearer credential or a `Basic` authorization scheme, login with an empty or whitespace-only `userName` or `password` returns `400` and login with a wrong password or wrong `userName` returns `401`, login with dev credentials succeeds, authenticated `GET /users` works, `GET /users/99999` returns `404` for a missing id, and the Angular dev server responds on port `4200`. See [README — Verify the stack](../README.md#verify-the-stack) for environment variable overrides.

## 3. Manual UI walkthrough

Use this when you touched Angular components, routing, interceptors, or the login flow. For component-level detail on the user list and editor, see [front-end-users.md](front-end-users.md).

| Step | Action | Expected result |
|------|--------|-----------------|
| 1 | Open `http://localhost:4200` while logged out | Redirect to `/account/login` |
| 2 | Sign in with `admin` / `123456789` | Land on home page (`/`) |
| 3 | Navigate to **Users** | User list loads (may be empty) |
| 4 | Create a user with a unique `loginName` | User appears in the list |
| 5 | Edit the user | Changes persist after refresh |
| 6 | Delete the user (confirm the browser dialog) | User removed from the list; canceling the dialog leaves the row |
| 7 | Log out and revisit `/users` | Redirect back to login |
| 8 | Log in, open `/account/register`, submit with unique `username` / name fields | Success alert; redirect to `/users` with the new row visible (session unchanged) |
| 9 | Open `/account/register` while logged out | Immediate redirect to `/account/login` (no form shown) |

**Register page note:** `POST /users` requires a JWT. The register form is not public sign-up — log in first. See [README — Authentication vs user data](../README.md#authentication-vs-user-data) and [front-end-login-register.md](front-end-login-register.md#submit-flow).

### 3.1 Accessibility spot checks (optional)

Run these when you change templates, button types, loading spinners, or navigation links. They complement the unit tests that assert `aria-label` and `aria-busy` on key controls — see [front-end-shell.md](front-end-shell.md), [front-end-login-register.md](front-end-login-register.md), and [front-end-users.md](front-end-users.md).

Use browser DevTools → **Accessibility** tree (or VoiceOver/NVDA if available) while logged in:

| Area | What to confirm |
|------|-----------------|
| Navbar | `<nav>` is exposed with **Main navigation**; **Home**, **Users**, and **Log out** have distinct accessible names (not only visible text) |
| App shell | **Skip to main content** link is the first focusable control and moves focus to `#main-content`; primary content is inside a **main** landmark (`.app-container` with `role="main"`) below the navbar |
| Home | **Manage Users** link has an accessible name that mentions user management |
| Login | During submit, the form is **busy** and the submit control name changes (e.g. signing in); decorative spinner is hidden from the accessibility tree |
| Register | Same busy/loading pattern as login; **Cancel** link has an accessible name |
| Users list | Table has a caption; column headers use `scope="col"`; while the list is loading, the table is **busy** and the loading row is announced (`role="status"`, `aria-live="polite"`); **Add User**, per-row **Edit**, and **Delete** have row-specific labels; delete-in-progress spinner is decorative only; after login with no rows, the empty-state message is announced (`role="status"`, `aria-live="polite"`) |
| Add / edit user | Address fields are grouped; **Save** and **Cancel** have clear names; busy state during save |

If you add a new primary action button, prefer `<button type="button">` for non-submit actions (delete, log out) so it never acts as an implicit form submit.

## 4. API spot checks

When you changed controllers, services, or DTOs, exercise endpoints beyond the smoke script:

- **REST Client:** Follow [rest-client-guide.md](rest-client-guide.md), then send requests from [api-examples.http](api-examples.http).
- **curl:** `TOKEN=$(make token)` then use the examples in [README — Try it with curl](../README.md#try-it-with-curl).
- **Response shapes:** Compare bodies against [api-responses.md](api-responses.md).
- **Edge cases:** Try invalid login (wrong password or wrong `userName`), missing JWT on list/get/create/update/delete user routes, non-`Bearer` auth (for example `Basic`), forged bearer token (invalid string on list or get-by-id, empty or whitespace-only `Bearer` credential, expired `exp`, or wrong signing key), negative `salary` on create or update, missing user IDs on `GET`/`PUT`/`DELETE` (`404`), and duplicate `loginName` on create or update (`409`) per [api-errors.md](api-errors.md). Those login, JWT rejection, not-found, conflict, and salary validation cases are covered by `ApiIntegrationTests` in CI.

## 5. Database changes

After editing entities or adding migrations:

```bash
make db-reset     # optional: confirm migrations apply on a clean volume
make migrate
make verify-api
```

When to prefer each database target: [faq.md — `make db-reset`](faq.md#when-should-i-run-make-db-reset), [`make migrate`](faq.md#when-should-i-run-make-migrate), and [`make verify-api`](faq.md#when-should-i-run-make-verify-api). Inspect schema or data with sqlcmd examples in [database.md](database.md).

## When something fails

| Failure | First step |
|---------|------------|
| `make ci` — `DevCredentialsSyncTests`, `HealthLivenessSyncTests`, `VerifyStackSyncTests`, `VsCodeTasksSyncTests`, or `MakefileSyncTests` | Align API code, scripts, tasks, Makefile, and every doc path cited in the test failure; see [Documentation sync guards](#documentation-sync-guards) and [ci-and-builds.md](ci-and-builds.md#documentation-sync-guards) |
| `make ci` — OpenSSL / Webpack error | Use Node.js 16 (`.nvmrc`); see [faq.md — Node.js version](faq.md#which-nodejs-version-should-i-use) and [ci-and-builds.md](ci-and-builds.md) |
| `make migrate` — connection refused or timed out | Ensure `make db-up` ran; see [faq.md — `make migrate`](faq.md#when-should-i-run-make-migrate) and [`make db-logs`](faq.md#when-should-i-run-make-db-logs) |
| `make verify` — front end check fails | Confirm `make run-frontend` is running, or use `make verify-api` — [faq.md — `make verify`](faq.md#when-should-i-run-make-verify) vs [`make verify-api`](faq.md#when-should-i-run-make-verify-api) |
| UI login works in curl but not browser | Clear `localStorage` for `http://localhost:4200`; confirm `environment.apiUrl` matches the API |

Full troubleshooting: [README — Troubleshooting](../README.md#troubleshooting). Command picker: [faq.md](faq.md).

## Related docs

- [faq.md](faq.md) — when to run Makefile targets and common setup/auth answers
- [CONTRIBUTING.md](../CONTRIBUTING.md) — pull request workflow
- [quick-start.md](quick-start.md) — install, run, and everyday commands
- [ci-and-builds.md](ci-and-builds.md) — what CI runs vs local smoke checks (including documentation sync guards)
- [solution-structure.md](solution-structure.md) — API test project layout and guarded file list
- [scripts.md](scripts.md) — shell scripts reference and when to use status vs verify
- [front-end-users.md](front-end-users.md) — Users module list/editor UI walkthrough reference
- [front-end-shell.md](front-end-shell.md) — navbar and home link accessibility patterns
- [front-end-login-register.md](front-end-login-register.md) — login/register busy states and link labels
- [code-map.md](code-map.md) — where to change API, auth, schema, and UI
