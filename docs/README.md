# Documentation

Supplementary guides and assets for local development. The main setup guide lives in the [repository README](../README.md).

For short answers on pre-merge checks (`make ci` vs runtime smoke tests), health probes vs stack verification, and where to start in this index, see [faq.md — when to run `make ci`](faq.md#when-should-i-run-make-ci), [faq.md — CI passes but verify fails](faq.md#make-ci-passes-but-make-verify-fails--why), [faq.md — health vs status vs verify](faq.md#what-is-the-difference-between-make-health-make-status-and-make-verify), and [faq.md — setup and tooling](faq.md#setup-and-tooling).

## Contents

| Resource | Description |
|----------|-------------|
| [onboarding.md](onboarding.md) | New contributor path: setup, reading order, first tasks, and pre-PR checks |
| [quick-start.md](quick-start.md) | One-page checklist: install, run, verify, pre-PR checks, and everyday commands |
| [day-2-workflows.md](day-2-workflows.md) | Daily dev loop, after `git pull`, API-only work, resets, and troubleshooting flow |
| [code-map.md](code-map.md) | Where to change API endpoints, auth, database schema, and Angular UI |
| [solution-structure.md](solution-structure.md) | .NET solution layout, project references, DI registration, and Angular folders |
| [database.md](database.md) | SQL Server connection, migrations, sqlcmd inspection, and reset |
| [domain-model.md](domain-model.md) | Entity ↔ API JSON ↔ SQL column mapping for `User` and `Address` |
| [api-resources.md](api-resources.md) | API DTO reference: `Credentials`, `Claims`, `UserResource`, `AddressResource`, and endpoint matrix |
| [repository-pattern.md](repository-pattern.md) | Repository + unit-of-work pattern, `GenericRepository`, and CRUD persistence flow |
| [automapper-mapping.md](automapper-mapping.md) | AutoMapper profile: entity ↔ DTO mapping, controller usage, and extension steps |
| [api-controllers.md](api-controllers.md) | API controller layer: `AuthController`, `UsersController`, routing conventions, and adding endpoints |
| [api-services.md](api-services.md) | Application services: `AuthService`, `UsersService`, DI registration, quirks, and add-service checklist |
| [api-jwt-authentication.md](api-jwt-authentication.md) | API-side JWT: login flow, token signing, bearer validation, and `[Authorize]` |
| [client-server-auth.md](client-server-auth.md) | Client vs server auth layers: AuthGuard/localStorage vs JWT middleware and `[Authorize]` |
| [cors-configuration.md](cors-configuration.md) | CORS policy for Angular ↔ API local dev, middleware order, and production tightening |
| [front-end-auth.md](front-end-auth.md) | How the Angular app stores the JWT, interceptors, and route guards |
| [front-end-interceptors.md](front-end-interceptors.md) | HTTP interceptor chain: JwtInterceptor, ErrorInterceptor, registration order, and error flow |
| [front-end-login-register.md](front-end-login-register.md) | AuthModule login/register forms, returnUrl flow, and register quirks |
| [fake-backend.md](fake-backend.md) | Tutorial fake-backend interceptor: legacy routes, localStorage, and removal steps |
| [account-service.md](account-service.md) | `AccountService` HTTP client: session, endpoints, component usage, and quirks |
| [front-end-users.md](front-end-users.md) | Users module: list, add/edit forms, CRUD flow, and known UI quirks |
| [front-end-alerts.md](front-end-alerts.md) | AlertService pub/sub, global `<alert>` component, and form error/success patterns |
| [front-end-shell.md](front-end-shell.md) | AppComponent navbar, global alert host, nested layouts, and HomeComponent quirks |
| [angular-routing.md](angular-routing.md) | Route map, lazy-loaded modules, AuthGuard, and navigation flow |
| [front-end-modules.md](front-end-modules.md) | Angular NgModule layout: AppModule, lazy Auth/Users modules, shared services, and pitfalls |
| [front-end-models.md](front-end-models.md) | Angular form fields vs API JSON (`loginName`, legacy register model, TypeScript types) |
| [api-users-crud.md](api-users-crud.md) | Per-endpoint Users CRUD walkthrough: controller, service, repository, and quirks |
| [api-responses.md](api-responses.md) | Example JSON response bodies for every `/api/v1` endpoint |
| [api-request-flow.md](api-request-flow.md) | HTTP middleware pipeline and layered flow from controller to SQL Server |
| [ci-and-builds.md](ci-and-builds.md) | GitHub Actions CI scope, workflow concurrency (`cancel-in-progress` per ref), `make ci` vs `make build`, documentation sync guards, and common failures |
| [manual-testing.md](manual-testing.md) | Pre-PR checklist: `make ci`, smoke tests, UI walkthrough, and API spot checks |
| [faq.md](faq.md) | Short answers: auth vs users, status vs verify, when to run `make help`, `make check-deps`, `make install`, `make install-ef`, `make build` / `make build-api` / `make build-frontend`, `make clean`, `make ci`, `make lint-frontend`, `make test` / `make test-api` / `make test-frontend` vs `make ci`, `make run-api` / `make run-frontend`, `make status`, `make health`, `make token`, `make verify` / `make verify-api`, `make setup`, `make db-up` / `make migrate` / `make db-down` / `make db-logs`, or `make db-reset`, CI vs smoke tests, cancelled workflow runs, and common pitfalls |
| [glossary.md](glossary.md) | Definitions for JWT, loginName vs userName, layers, and local-dev commands |
| [improvement-ideas.md](improvement-ideas.md) | Known gaps, intentional simplifications, and good first contribution ideas |
| [environment-variables.md](environment-variables.md) | Consolidated reference for Docker, API, Angular, script, and CI settings |
| [scripts.md](scripts.md) | Shell scripts reference: when to use status vs verify, exit codes, and examples |
| [api-errors.md](api-errors.md) | Error statuses, database constraint failures, and known API edge cases |
| [api-examples.http](api-examples.http) | REST Client requests for every `/api/v1` endpoint (login, CRUD, and error cases) |
| [rest-client-guide.md](rest-client-guide.md) | REST Client setup, `/health` liveness contract, JWT variables, and sync guards when editing `api-examples.http` |
| [vscode-setup.md](vscode-setup.md) | VS Code debugging (F5), workspace tasks, extensions, and REST Client workflow |
| [coding-standards.md](coding-standards.md) | EditorConfig, Git line endings, and formatting expectations for C# and Angular |
| [technology-stack.md](technology-stack.md) | Pinned .NET, Angular, EF Core, Node.js, and Docker versions with upgrade notes |
| [../scripts/check-deps.sh](../scripts/check-deps.sh) | Verify Docker, .NET, Node.js, npm, and curl are installed (`make check-deps`) |
| [../scripts/health.sh](../scripts/health.sh) | Ping `GET /health` on the running API (`make health`) |
| [../scripts/get-token.sh](../scripts/get-token.sh) | `GET /health`, then fetch a JWT from the running API (`make token`) |
| [../scripts/status.sh](../scripts/status.sh) | Show whether database, API, and front end are running (`make status`) |
| [../scripts/verify-stack.sh](../scripts/verify-stack.sh) | Smoke-check database, API auth, and front end (`make verify`, `make verify-api` with `SKIP_FRONTEND=1`) |
| [../scripts/npm-front-end.sh](../scripts/npm-front-end.sh) | Run npm in `front-end/` with `NODE_OPTIONS` on Node 17+ (`make build-frontend`, `make run-frontend`, `make test-frontend`, `make lint-frontend`, front-end steps in `make ci`) |
| [../scripts/wait-for-db.sh](../scripts/wait-for-db.sh) | Poll until the SQL Server container is ready (`make migrate` runs this first) |
| [../scripts/defaults.sh](../scripts/defaults.sh) | Shared `API_URL`, auth, and front-end URL defaults sourced by smoke scripts (not run directly) |

## Quick start

New to the project? Start with **[onboarding.md](onboarding.md)** for setup, a suggested reading order, and first tasks. Use **[quick-start.md](quick-start.md)** as a one-page command checklist.

For the full guide, follow [Getting started](../README.md#getting-started) in the README, then:

1. Start the API: `make run-api`.
2. Optional: follow **[vscode-setup.md](vscode-setup.md)** to debug the API from the editor or run Makefile tasks from **Run Task…**.
3. Follow **[rest-client-guide.md](rest-client-guide.md)** to send requests from `api-examples.http` (install REST Client, log in, capture the JWT).

## Environment variables

Script overrides (`API_URL`, `AUTH_USER`, `AUTH_PASSWORD`, `FRONTEND_URL`, `SKIP_FRONTEND`) and application settings (connection strings, JWT secret, Angular `apiUrl`) are documented in **[environment-variables.md](environment-variables.md)**. Default script values are defined in **[../scripts/defaults.sh](../scripts/defaults.sh)** (aligned with `AuthService` dev credentials).

For per-script behavior, Makefile equivalents, and when to use `status` vs `verify`, see **[scripts.md](scripts.md)**. Run `./scripts/<name>.sh --help` for inline usage.

## Related docs

- [faq.md](faq.md) — Makefile targets, smoke scripts, CI vs `make verify`, and common pitfalls
- [quick-start.md](quick-start.md) — one-page install, run, and pre-PR command checklist
- [onboarding.md](onboarding.md) — reading order, first tasks, and documentation sync guards
- [manual-testing.md](manual-testing.md) — pre-PR smoke and UI walkthrough beyond `make ci`
- [improvement-ideas.md](improvement-ideas.md) — intentional gaps and good first contribution ideas

## Related project docs

- [CONTRIBUTING.md](../CONTRIBUTING.md) — workflow, builds, and pull request expectations
- [SECURITY.md](../SECURITY.md) — reporting vulnerabilities, known sample-app limitations, and CI documentation sync guards when changing dev defaults or smoke scripts
