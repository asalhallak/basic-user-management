# Contributing

Thank you for improving this sample project. The goal is to keep changes small, well documented, and easy to review.

For short answers on pre-PR checks (`make ci` vs runtime smoke), when to run `make lint-frontend`, cancelled GitHub Actions runs on rapid pushes, and where dev credentials must stay aligned after doc edits, see [docs/faq.md — when to run `make ci`](docs/faq.md#when-should-i-run-make-ci), [faq — `make verify`](docs/faq.md#when-should-i-run-make-verify), [faq — `make lint-frontend`](docs/faq.md#when-should-i-run-make-lint-frontend), [faq — cancelled CI runs](docs/faq.md#why-did-github-actions-cancel-my-ci-run), and [faq — default credentials](docs/faq.md#where-are-the-default-login-credentials-defined).

Formatting and line-ending rules are documented in [docs/coding-standards.md](docs/coding-standards.md) (`.editorconfig` and `.gitattributes`).

## Before you start

1. Read the [README](README.md) for architecture, prerequisites, and local setup. New contributors: follow [docs/onboarding.md](docs/onboarding.md) for setup, reading order, and first tasks (or the shorter [docs/quick-start.md](docs/quick-start.md) checklist). Automated and AI-assisted contributors should also read [AGENTS.md](AGENTS.md).
2. Skimming [docs/code-map.md](docs/code-map.md) helps you find the right files when changing API, auth, or UI behavior.
3. Verify your machine has the required tools:

   ```bash
   make check-deps
   ```

   When to run it: [docs/faq.md — `make check-deps`](docs/faq.md#when-should-i-run-make-check-deps).

4. Install dependencies and prepare the database:

   ```bash
   make install
   make setup
   ```

   When to run those: [docs/faq.md — `make install`](docs/faq.md#when-should-i-run-make-install) and [`make setup`](docs/faq.md#when-should-i-run-make-setup).

## Local development workflow

Run the API and front end in separate terminals:

```bash
make run-api       # terminal 1 — http://localhost:5000
make run-frontend  # terminal 2 — http://localhost:4200
```

Smoke-test the stack when both are running:

```bash
make status   # quick report before running full checks
make health   # GET /health liveness (fails fast if the API is down or degraded)
make verify
```

For API-only checks (no Angular dev server):

```bash
make health     # same liveness probe as verify-stack uses first
make verify-api
```

When to use each smoke command: [docs/faq.md — `make run-api`](docs/faq.md#when-should-i-run-make-run-api), [`make run-frontend`](docs/faq.md#when-should-i-run-make-run-frontend), [`make status`](docs/faq.md#when-should-i-run-make-status), [`make health`](docs/faq.md#when-should-i-run-make-health), [`make verify`](docs/faq.md#when-should-i-run-make-verify), and [`make verify-api`](docs/faq.md#when-should-i-run-make-verify-api).

### API testing

- **Documentation index:** See [`docs/README.md`](docs/README.md) for script usage, environment variables, and related assets. Per-script behavior and Makefile equivalents: [`docs/scripts.md`](docs/scripts.md).
- **VS Code:** See [`docs/vscode-setup.md`](docs/vscode-setup.md) for debugging the API (F5), workspace tasks, and extension setup.
- **REST Client:** Follow [`docs/rest-client-guide.md`](docs/rest-client-guide.md), then open [`docs/api-examples.http`](docs/api-examples.http) in VS Code or a JetBrains IDE. The [recommended extensions](.vscode/extensions.json) include REST Client.
- **API liveness:** Run `make health` or [`scripts/health.sh`](scripts/health.sh) to confirm `GET /health` returns `200` before longer smoke tests — see [docs/faq.md — `make health`](docs/faq.md#when-should-i-run-make-health).
- **curl:** Use [`scripts/get-token.sh`](scripts/get-token.sh) or `make token`, then follow the examples in [README — Try it with curl](README.md#try-it-with-curl) and [docs/faq.md — `make token`](docs/faq.md#when-should-i-run-make-token).

### Builds

```bash
make build          # API + front end
make build-api      # .NET solution only
make build-frontend # Angular production build
make test           # All unit tests (API + front end; run after make build)
make lint-frontend  # TSLint on the Angular app (not part of CI; run for TS/HTML changes)
make ci             # Same steps as GitHub Actions (restore + npm ci + production build + tests)
make clean          # Remove .NET bin/obj and front-end dist (before a fresh build)
```

When to run each build target: [docs/faq.md — `make build`](docs/faq.md#when-should-i-run-make-build), [`make build-api` / `make build-frontend`](docs/faq.md#when-should-i-run-make-build-api-or-make-build-frontend), [`make test`](docs/faq.md#when-should-i-run-make-test), [`make test-api`](docs/faq.md#when-should-i-run-make-test-api), [`make test-frontend`](docs/faq.md#when-should-i-run-make-test-frontend), [`make lint-frontend`](docs/faq.md#when-should-i-run-make-lint-frontend), [`make ci`](docs/faq.md#when-should-i-run-make-ci), and [`make clean`](docs/faq.md#when-should-i-run-make-clean).

CI runs `make ci` on every push and pull request to `main` (see [`.github/workflows/ci.yml`](.github/workflows/ci.yml)). For what CI covers (and does not), how it differs from `make build` and `make verify`, and common failure fixes, see [`docs/ci-and-builds.md`](docs/ci-and-builds.md).

`dotnet test` (via `make test-api` / `make ci`) also runs **documentation sync guards** — xUnit tests that fail when dev login defaults, `GET /health` liveness strings, `verify-stack.sh` step counts, VS Code task labels, or Makefile targets drift between API code, shell scripts, editor config, and docs. If you change `AuthService` credentials, `HealthLiveness`, smoke scripts, `.vscode/tasks.json`, the root `Makefile`, or related README tables, update every guarded path listed in [`docs/solution-structure.md — UserManagement.API.Tests`](docs/solution-structure.md#usermanagementapitests) and see [`docs/ci-and-builds.md — Documentation sync guards`](docs/ci-and-builds.md#documentation-sync-guards) for troubleshooting.

## Making changes

- **Scope:** Prefer focused changes. Documentation and small tooling improvements are welcome. Not sure what to work on? See [docs/improvement-ideas.md](docs/improvement-ideas.md) for known gaps and suggested first contributions.
- **Conventions:** Match existing naming, layout, and Makefile patterns in the repository.
- **Editor settings:** [`.editorconfig`](.editorconfig) defines shared indentation and line-ending defaults for C#, TypeScript, Markdown, and shell scripts. Most editors apply it automatically. [`.gitattributes`](.gitattributes) keeps LF line endings in Git (especially for shell scripts).
- **Secrets:** Do not commit real credentials. `appsettings.json` and `docker-compose.yml` use development-only values. See [SECURITY.md](SECURITY.md) for the full list of intentional sample-app limitations.
- **Database:** After schema changes, add an EF Core migration under `UserManagementAPI/UserManagement.DataAccess.EFCore/Migrations/` and document any new setup steps in the README. See [docs/database.md](docs/database.md) for connection settings, sqlcmd inspection, and reset.

## Pull requests

1. Branch from `main` with a descriptive name (for example `docs/add-troubleshooting-note`).
2. Run `make ci` (or `make build` during iteration) — [docs/faq.md — `make ci`](docs/faq.md#when-should-i-run-make-ci) and [`make build`](docs/faq.md#when-should-i-run-make-build). When you change Angular TypeScript or templates, also run `make lint-frontend` (TSLint is not part of CI) — see [docs/faq.md — `make lint-frontend`](docs/faq.md#when-should-i-run-make-lint-frontend). When your change affects runtime behavior, also run `make health` and then `make verify` (full stack) or `make verify-api` (API, auth, database, or scripts only), and follow the [manual testing checklist](docs/manual-testing.md); see [docs/faq.md — `make health`](docs/faq.md#when-should-i-run-make-health), [`make verify`](docs/faq.md#when-should-i-run-make-verify), and [`make verify-api`](docs/faq.md#when-should-i-run-make-verify-api).
3. Open a pull request against `main`. GitHub pre-fills [`.github/pull_request_template.md`](.github/pull_request_template.md) with a short checklist—fill in the summary and check applicable boxes.
4. Link related issues when applicable.

## Getting help

- **Troubleshooting:** See [README — Troubleshooting](README.md#troubleshooting).
- **FAQ:** See [`docs/faq.md`](docs/faq.md) for auth vs users, `status` vs `verify`, and CI vs smoke tests.
- **Configuration:** See [README — Configuration reference](README.md#configuration-reference) and [`docs/environment-variables.md`](docs/environment-variables.md).
