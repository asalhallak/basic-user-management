# Agent instructions

Guidance for automated and AI-assisted contributors working in this repository.

## What this project is

Full-stack sample: ASP.NET Core 3.1 API + Angular 11 SPA + SQL Server (Docker). JWT auth, user CRUD, layered .NET solution. Intended for learning and demos — not production-ready auth or secrets handling.

## Where to look first

| Goal | Start here |
|------|------------|
| Local setup and commands | [README.md](README.md), [docs/quick-start.md](docs/quick-start.md) |
| Human contributor flow | [CONTRIBUTING.md](CONTRIBUTING.md), [docs/onboarding.md](docs/onboarding.md) |
| Find the right files | [docs/code-map.md](docs/code-map.md) |
| API behavior and errors | [docs/api-errors.md](docs/api-errors.md), [docs/api-responses.md](docs/api-responses.md) |
| CI and pre-PR checks | [docs/ci-and-builds.md](docs/ci-and-builds.md), [docs/manual-testing.md](docs/manual-testing.md) |
| Common setup and workflow questions | [docs/faq.md](docs/faq.md) |

For short answers on Makefile targets (`check-deps`, `install`, `setup`, `ci`, `test-api`), default dev credentials, login vs user records, and whether the sample is safe to deploy, see [docs/faq.md — default credentials](docs/faq.md#where-are-the-default-login-credentials-defined), [faq — login vs user record](docs/faq.md#i-created-a-user--why-cant-i-log-in-with-that-account), [faq — `make ci`](docs/faq.md#when-should-i-run-make-ci), and [faq — deploy safety](docs/faq.md#is-this-project-safe-to-deploy).

## Commands (repository root)

```bash
make check-deps   # required tools on PATH
make ci           # same build + tests as GitHub Actions (no Docker/dev servers)
make test-api     # .NET tests including documentation sync guards
make test         # API + front-end unit tests (after make build)
```

Runtime smoke (requires `make setup`, `make run-api`, and usually `make run-frontend`):

```bash
make health       # GET /health liveness only
make verify-api   # API smoke without Angular dev server
make verify       # full stack including port 4200
```

Default dev login: `admin` / `123456789` (defined in `AuthService`; many docs and scripts must stay aligned — see below).

## Documentation sync guards

`make test-api` runs xUnit tests that fail when these drift apart:

- Dev credentials (`DevCredentialsSyncTests`)
- `GET /health` liveness strings (`HealthLivenessSyncTests`)
- `verify-stack.sh` step count (`VerifyStackSyncTests`)
- `.vscode/tasks.json` labels (`VsCodeTasksSyncTests`)
- Makefile targets vs README Makefile table (`MakefileSyncTests`)

If you change `AuthService` dev credentials, `HealthLiveness`, smoke scripts, the root `Makefile`, or related README/docs tables, update every guarded path listed in [docs/solution-structure.md — UserManagement.API.Tests](docs/solution-structure.md#usermanagementapitests).

## Change guidelines

- Keep diffs focused; match existing style ([docs/coding-standards.md](docs/coding-standards.md)).
- Do not commit real secrets, production passwords, or personal data.
- Prefer `make ci` (or `make test-api` when only API/docs/scripts changed) before opening a PR.
- When setup, scripts, or workflow change, update README and/or CONTRIBUTING as appropriate.

## Project layout (short)

- `UserManagementAPI/` — .NET solution (API, Domain, EF Core, Tests)
- `front-end/` — Angular app (`src/app/auth`, `users`, `services`, `helpers`)
- `scripts/` — smoke and helper shell scripts used by the Makefile
- `docs/` — extended documentation index in [docs/README.md](docs/README.md)