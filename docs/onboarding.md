# Contributor onboarding

A short path from clone to your first useful change. For full setup steps, see [quick-start.md](quick-start.md). For pull request expectations, see [CONTRIBUTING.md](../CONTRIBUTING.md).

## 10-minute setup

From the repository root:

```bash
make check-deps
make install
make setup
```

When to run those steps: [faq.md — `make check-deps`](faq.md#when-should-i-run-make-check-deps), [`make install`](faq.md#when-should-i-run-make-install), and [`make setup`](faq.md#when-should-i-run-make-setup).

Run the stack in two terminals, then smoke-test:

```bash
# Terminal 1
make run-api

# Terminal 2
make run-frontend

# Terminal 3 (after API is up; front end required for full verify)
make health    # optional quick check: GET /health → 200 and body Healthy
make verify
```

`make health` only needs the API process (`make run-api`). Use it before `make verify` when you want to confirm liveness without starting the Angular dev server. See [quick-start.md — Verify everything works](quick-start.md#verify-everything-works) and [scripts.md — health.sh](scripts.md#healthsh).

Sign in at `http://localhost:4200` with `admin` / `123456789`.

## Suggested reading order

Read in this order the first time you touch the project:

| Step | Doc | Why |
|------|-----|-----|
| 1 | [quick-start.md](quick-start.md) | Install, run, and verify the stack |
| 2 | [day-2-workflows.md](day-2-workflows.md) | Daily loop, after `git pull`, resets, and quick troubleshooting |
| 3 | [glossary.md](glossary.md) | Terms like `loginName`, JWT, and fake backend |
| 4 | [solution-structure.md](solution-structure.md) | How the .NET projects and Angular app folders fit together |
| 5 | [code-map.md](code-map.md) | Where to change API, auth, schema, and UI |
| 6 | [faq.md](faq.md) | Common pitfalls (auth vs users, `status` vs `verify`) |
| 7 | [improvement-ideas.md](improvement-ideas.md) | Known gaps and good first tasks if you are looking for what to build |
| 8 | [SECURITY.md](../SECURITY.md) | Intentional demo limitations (hardcoded login, JWT secret, CORS) and how to report vulnerabilities |

Then branch by what you are changing:

| Goal | Read next |
|------|-----------|
| API or services | [api-controllers.md](api-controllers.md), [api-services.md](api-services.md), [api-jwt-authentication.md](api-jwt-authentication.md), [api-resources.md](api-resources.md), [cors-configuration.md](cors-configuration.md), [api-request-flow.md](api-request-flow.md), [api-users-crud.md](api-users-crud.md), [automapper-mapping.md](automapper-mapping.md), [repository-pattern.md](repository-pattern.md), [api-responses.md](api-responses.md), [api-errors.md](api-errors.md) |
| Angular / JWT | [client-server-auth.md](client-server-auth.md), [front-end-modules.md](front-end-modules.md), [front-end-auth.md](front-end-auth.md), [front-end-interceptors.md](front-end-interceptors.md), [front-end-login-register.md](front-end-login-register.md), [fake-backend.md](fake-backend.md), [account-service.md](account-service.md), [front-end-users.md](front-end-users.md), [front-end-alerts.md](front-end-alerts.md), [front-end-shell.md](front-end-shell.md), [angular-routing.md](angular-routing.md), [api-jwt-authentication.md](api-jwt-authentication.md), [front-end-models.md](front-end-models.md), [README — Front-end and API integration](../README.md#front-end-and-api-integration) |
| Database / migrations | [database.md](database.md), [code-map.md — Add an EF Core migration](code-map.md#add-an-ef-core-migration) |
| Scripts / Makefile | [scripts.md](scripts.md), [environment-variables.md](environment-variables.md) |
| Before opening a PR | [manual-testing.md](manual-testing.md), [ci-and-builds.md](ci-and-builds.md), [coding-standards.md](coding-standards.md) |
| Version / upgrade questions | [technology-stack.md](technology-stack.md) — pinned .NET, Angular, Node.js, and EF Core versions |

## First hands-on tasks

Good low-risk ways to learn the codebase:

1. **API-only smoke test** — Run `make setup`, `make run-api`, then `make health` (liveness only) and `make verify-api` without starting the Angular dev server.
2. **REST Client** — Follow [rest-client-guide.md](rest-client-guide.md) and send requests from [api-examples.http](api-examples.http).
3. **Trace a request** — Log in, list users, and follow the flow in [api-users-crud.md](api-users-crud.md) (per-endpoint) or [api-request-flow.md](api-request-flow.md) (middleware pipeline).
4. **UI walkthrough** — Complete the table in [manual-testing.md](manual-testing.md#3-manual-ui-walkthrough).

## Before you open a pull request

```bash
make ci
```

When you change Angular TypeScript or templates, also run `make lint-frontend` (TSLint is not part of CI) — [faq.md — `make lint-frontend`](faq.md#when-should-i-run-make-lint-frontend). See [CONTRIBUTING.md — Pull requests](../CONTRIBUTING.md#pull-requests) and [faq.md — `make ci`](faq.md#when-should-i-run-make-ci).

When your change affects runtime behavior, also run `make verify` (or `make verify-api` for API-only work) and follow [manual-testing.md](manual-testing.md) — [faq.md — `make verify`](faq.md#when-should-i-run-make-verify) and [faq.md — `make verify-api`](faq.md#when-should-i-run-make-verify-api). For unit tests without reinstalling npm packages, use `make test` after `make build` — [faq.md — `make test`](faq.md#when-should-i-run-make-test).

Documentation-only changes don't require `make verify`; `make ci` is still the minimum check before opening a PR.

If you change dev login defaults, `GET /health` liveness strings, or `verify-stack.sh` steps, update every guarded file path — `make test-api` runs **documentation sync guards** that fail CI on drift. See [SECURITY.md — Documentation sync guards (CI)](../SECURITY.md#documentation-sync-guards-ci), [manual-testing.md — Documentation sync guards](manual-testing.md#documentation-sync-guards), and [solution-structure.md — UserManagement.API.Tests](solution-structure.md#usermanagementapitests).

In VS Code, **Terminal → Run Task… → ci** (or **test**, **lint-frontend**, **verify**, **verify-api**, **clean**, **db-down**, **db-logs**, **db-reset**) runs the same Makefile targets from [`.vscode/tasks.json`](../.vscode/tasks.json). See [vscode-setup.md](vscode-setup.md).

## Related docs

- [docs/README.md](README.md) — full documentation index
- [CONTRIBUTING.md](../CONTRIBUTING.md) — branch naming, PR checklist, conventions
- [SECURITY.md](../SECURITY.md) — sample-app security limitations, safe local use, and CI documentation sync guards
- [README](../README.md) — architecture, API reference, troubleshooting
