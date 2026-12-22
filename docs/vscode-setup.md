# VS Code setup

Use this guide to debug the API, run common tasks, and send REST requests from Visual Studio Code. When you are unsure which `make` target or VS Code task to run, see [faq.md](faq.md) (for example [setup vs `db-up` vs `migrate`](faq.md#what-is-the-difference-between-make-setup-make-db-up-and-make-migrate) and [health vs `status` vs `verify`](faq.md#what-is-the-difference-between-make-health-make-status-and-make-verify)).

## Recommended extensions

Open the workspace and install the extensions listed in [`.vscode/extensions.json`](../.vscode/extensions.json):

| Extension | Purpose |
|-----------|---------|
| C# (`ms-dotnettools.csharp`) | .NET debugging and IntelliSense |
| Angular Language Service (`angular.ng-template`) | Angular templates and navigation |
| REST Client (`humao.rest-client`) | Send requests from `docs/api-examples.http` |

VS Code prompts you to install recommended extensions when you open the folder.

## Workspace settings

[`.vscode/settings.json`](../.vscode/settings.json) configures:

- **REST Client** — `baseUrl` is set to `http://localhost:5000/api/v1` for `api-examples.http`
- **File explorer** — hides `node_modules`, `bin`, and `obj` folders

## First-time setup

From a terminal in the repository root:

```bash
make check-deps
make install
make setup
```

When to run those steps: [faq.md — `make check-deps`](faq.md#when-should-i-run-make-check-deps), [`make install`](faq.md#when-should-i-run-make-install), and [`make setup`](faq.md#when-should-i-run-make-setup).

Or run **check-deps**, then **install**, then **setup**: **Terminal → Run Task… → check-deps**, **install**, **setup**. To start only the database or re-apply migrations after the container is healthy, use **db-up** or **migrate** instead of full **setup** — see [faq.md — `make db-up`](faq.md#when-should-i-run-make-db-up) and [`make migrate`](faq.md#when-should-i-run-make-migrate).

## Debug the API

1. Start the database if it is not already running: `make db-up` or `make setup` — see [faq.md — `make db-up`](faq.md#when-should-i-run-make-db-up) and [`make setup`](faq.md#when-should-i-run-make-setup).
2. Open **Run and Debug** (Ctrl+Shift+D / Cmd+Shift+D).
3. Select **Launch API** and press F5.

The debugger builds the API project, starts it on `http://localhost:5000`, and attaches breakpoints in controllers and services.

To attach to an API process started elsewhere (for example `make run-api`), choose **Attach to API** and pick the `UserManagement.API` process.

## Run tasks from the editor

**Terminal → Run Task…** lists Makefile-backed tasks from [`.vscode/tasks.json`](../.vscode/tasks.json):

| Task | Equivalent | Notes |
|------|------------|-------|
| `build-api` | `make build-api` | Default build task (Ctrl+Shift+B / Cmd+Shift+B) — see [faq.md](faq.md#when-should-i-run-make-build-api-or-make-build-frontend) |
| `build-frontend` | `make build-frontend` | Production Angular build (`ng build` via `scripts/npm-front-end.sh`; sets `NODE_OPTIONS` on Node 17+) — see [faq.md](faq.md#when-should-i-run-make-build-api-or-make-build-frontend) |
| `check-deps` | `make check-deps` | Verify Docker, .NET, Node.js, npm, and curl (warnings only for version drift; missing tools fail the task) — see [faq.md](faq.md#when-should-i-run-make-check-deps) |
| `help` | `make help` | List every Makefile target and short description in the task terminal (same as `make help` from the shell) — see [faq.md](faq.md#when-should-i-run-make-help) |
| `install` | `make install` | `npm install`, `dotnet restore`, and ensure `dotnet-ef` is installed (run once per clone or after dependency changes) — see [faq.md](faq.md#when-should-i-run-make-install) |
| `install-ef` | `make install-ef` | Install the `dotnet-ef` global tool only (when `make check-deps` warns it is missing or before `migrate` if `dotnet ef` is not on PATH) — see [faq.md](faq.md#when-should-i-run-make-install-ef) |
| `setup` | `make setup` | Start SQL Server and apply migrations — see [faq.md](faq.md#when-should-i-run-make-setup) |
| `db-up` | `make db-up` | Start the SQL Server container only (no migrations) — see [faq.md](faq.md#when-should-i-run-make-db-up) |
| `db-down` | `make db-down` | Stop the SQL Server container (`docker compose down`) — see [faq.md](faq.md#when-should-i-run-make-db-down) |
| `db-logs` | `make db-logs` | Follow SQL Server container logs until you cancel the task (migration troubleshooting) — see [faq.md](faq.md#when-should-i-run-make-db-logs) |
| `db-reset` | `make db-reset` | Remove the database volume and run `make setup` (wipe data) — see [faq.md](faq.md#when-should-i-run-make-db-reset) |
| `migrate` | `make migrate` | Wait for SQL Server health, then apply EF Core migrations — see [faq.md](faq.md#when-should-i-run-make-migrate) |
| `run-api` | `make run-api` | Background task; API listens on port 5000 — see [faq.md](faq.md#when-should-i-run-make-run-api) |
| `run-frontend` | `make run-frontend` | Background task; Angular dev server on port 4200 — see [faq.md](faq.md#when-should-i-run-make-run-frontend) |
| `health` | `make health` | Quick `GET /health` liveness check (run after starting the API) — see [faq.md](faq.md#when-should-i-run-make-health) |
| `status` | `make status` | Informational report: database container, API, and front-end reachability (always exits 0) — see [faq.md](faq.md#when-should-i-run-make-status) |
| `verify-api` | `make verify-api` | API-only smoke test via `verify-stack.sh` (`SKIP_FRONTEND=1`; requires Docker and a running API, not the Angular dev server) — see [faq.md](faq.md#when-should-i-run-make-verify-api) |
| `verify` | `make verify` | Full stack smoke test via `verify-stack.sh` (requires Docker, a running API, and the Angular dev server on port 4200) — see [faq.md](faq.md#when-should-i-run-make-verify) |
| `token` | `make token` | `GET /health`, then print a JWT to the task terminal (API must be running; same as `scripts/get-token.sh`) — see [faq.md](faq.md#when-should-i-run-make-token) |
| `lint-frontend` | `make lint-frontend` | TSLint on the Angular app (not part of CI; run before PRs that touch `front-end/`) — see [faq.md](faq.md#when-should-i-run-make-lint-frontend) |
| `test-api` | `make test-api` | .NET unit and integration tests only (includes documentation sync guards; no database required) — see [faq.md](faq.md#when-should-i-run-make-test-api) |
| `test-frontend` | `make test-frontend` | Headless Karma unit tests for the Angular app (matches CI; no database required) — see [faq.md](faq.md#when-should-i-run-make-test-frontend) |
| `test` | `make test` | Run API and front-end unit tests (`test-api` then `test-frontend`; no database required) — see [faq.md](faq.md#when-should-i-run-make-test) |
| `ci` | `make ci` | Same build and test steps as GitHub Actions CI (no database required; recommended before opening a PR) — see [faq.md](faq.md#when-should-i-run-make-ci) |
| `clean` | `make clean` | Delete .NET `bin`/`obj` and `front-end/dist` (use before `ci` for a clean compile) — see [faq.md](faq.md#when-should-i-run-make-clean) |

Start `run-api` and `run-frontend` in separate task terminals when you prefer tasks over `make` in a shell. For database resets and log tailing, use **db-reset** or **db-logs** from the same menu (see [day-2-workflows.md — Reset local state](day-2-workflows.md#reset-local-state)).

When you add or rename a task in [`.vscode/tasks.json`](../.vscode/tasks.json), add a matching row to the table above. `VsCodeTasksSyncTests` in `make test-api` fails CI when a `label` is missing from this file (see [glossary.md — VS Code tasks](glossary.md#local-development)).

## Test endpoints with REST Client

1. Start the API (`make run-api`, the **run-api** task, or **Launch API** debug configuration).
2. Optional: confirm liveness before login — **Terminal → Run Task… → health**, `make health` in a shell, or send the **Health** request in the file (expects body `Healthy`). To capture a JWT without REST Client, run the **token** task (prints the bearer token to the terminal).
3. Open [`docs/api-examples.http`](api-examples.http).
4. Send **Log in**, then use the captured JWT for protected routes.

See [rest-client-guide.md](rest-client-guide.md) for variable capture, request order, and troubleshooting.

## Related docs

- [faq.md](faq.md) — when to run Makefile targets and VS Code tasks, and common pitfalls
- [quick-start.md](quick-start.md) — install, run, and verify the full stack
- [code-map.md](code-map.md) — where to change API, auth, and UI code
- [CONTRIBUTING.md](../CONTRIBUTING.md) — pull request workflow
