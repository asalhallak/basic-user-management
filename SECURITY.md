# Security Policy

This repository is a **sample application for learning and local development**. It is not hardened for production use.

For short answers on deployment safety, default dev credentials, login vs user records, register `401`, and JWT session expiry vs route guards, see [docs/faq.md — deploy safety](docs/faq.md#is-this-project-safe-to-deploy), [faq — default credentials](docs/faq.md#where-are-the-default-login-credentials-defined), [faq — login vs user record](docs/faq.md#i-created-a-user--why-cant-i-log-in-with-that-account), [faq — register `401`](docs/faq.md#why-does-the-register-page-return-401), and [faq — session expired](docs/faq.md#why-can-i-open-protected-pages-but-api-calls-fail-with-session-expired).

## Supported versions

Only the latest commit on the `main` branch is maintained. There are no long-term release branches or security backports.

## Reporting a vulnerability

If you discover a security issue in this repository (for example, a dependency with a known CVE or an unintended exposure in the sample code), please report it responsibly:

1. **Do not** open a public GitHub issue for sensitive findings.
2. Open a [private security advisory](https://github.com/asalhallak/basic-user-management/security/advisories/new) on GitHub, or contact the repository owner through GitHub.

We will acknowledge reports and work toward a fix or documentation update as appropriate for a sample project.

## Known limitations (by design)

The following behaviors are intentional for local demos but **must be changed before any real deployment**:

| Area | Current behavior | Risk |
|------|------------------|------|
| Authentication | Hardcoded `admin` / `123456789` in `AuthService` | Anyone with repo access knows the login |
| JWT secret | Development value in `appsettings.json` | Tokens can be forged if the secret leaks |
| Database password | Default SA password in `docker-compose.yml` and connection string | Trivial credential guessing on exposed hosts |
| HTTPS | JWT bearer allows HTTP (`RequireHttpsMetadata = false`) | Tokens can be intercepted on untrusted networks |
| CORS | Permissive origins for local Angular dev | Cross-origin abuse if exposed publicly |
| User registration | `POST /users` requires a JWT; not a public sign-up flow | Misconfiguration if exposed without understanding auth model |

## Safe local use

- Run the stack on `localhost` only unless you understand the exposure.
- Do not commit real credentials, API keys, or production connection strings.
- Replace `JwtSecret`, database passwords, and authentication logic before deploying anywhere reachable from the internet.
- Use `make check-deps` and the [README troubleshooting guide](README.md#troubleshooting) for setup issues—not security hardening.

## Changing development login credentials locally

The sample login (`admin` / `123456789`) is defined in `AuthService.DevUserName` and `AuthService.DevPassword`. You may change these on your machine for personal demos, but **do not commit ad-hoc passwords** unless you update every place CI guards for drift.

1. Edit the constants in `UserManagementAPI/UserManagement.API/Services/AuthService.cs`.
2. Update the mirrored defaults listed in [docs/solution-structure.md](docs/solution-structure.md#usermanagementapitests) (for example `scripts/defaults.sh`, `docs/api-examples.http`, and the README [default login](README.md#default-login) table). The `DevCredentialsSyncTests` suite fails CI when those sources disagree with the API.
3. Run `make test-api` (or `make ci`) before pushing.

For production-style auth, replace hardcoded validation entirely—see [docs/improvement-ideas.md](docs/improvement-ideas.md) and [SECURITY.md — Known limitations](#known-limitations-by-design).

## Documentation sync guards (CI)

`dotnet test` runs xUnit **sync guards** that keep sample defaults consistent across the API, shell scripts, and docs. They are not security controls, but they prevent accidental commits that leave smoke checks, REST examples, or the README out of step with runtime behavior (which can hide misconfiguration during local testing).

| Guard | Change that triggers it | What to update |
|-------|-------------------------|----------------|
| `DevCredentialsSyncTests` | `AuthService` dev username/password | Paths listed in [docs/solution-structure.md — UserManagement.API.Tests](docs/solution-structure.md#usermanagementapitests) (for example `scripts/defaults.sh`, README [default login](README.md#default-login), and related docs) |
| `HealthLivenessSyncTests` | `HealthLiveness` response bodies or `Content-Type` | `scripts/defaults.sh` (`HEALTH_LIVENESS_*`), [docs/environment-variables.md](docs/environment-variables.md#shell-script-variables), [docs/glossary.md](docs/glossary.md), and health/smoke script behavior |
| `VerifyStackSyncTests` | `verify-stack.sh` step count or descriptions | README, [docs/faq.md](docs/faq.md), [docs/scripts.md — verify-stack.sh](docs/scripts.md#verify-stacksh), and the script’s `--help` output |
| `VsCodeTasksSyncTests` | Task `label` added or renamed in `.vscode/tasks.json` | Task table in [docs/vscode-setup.md](docs/vscode-setup.md) and [docs/glossary.md — VS Code tasks](docs/glossary.md#local-development) |
| `MakefileSyncTests` | `##`-documented target added or renamed in the root `Makefile` | Row in README [Makefile shortcuts](README.md#makefile-shortcuts) and [docs/glossary.md — Makefile shortcuts (README)](docs/glossary.md#local-development) |

Run `make test-api` after any of these edits. For troubleshooting, see [docs/ci-and-builds.md — Documentation sync guards](docs/ci-and-builds.md#documentation-sync-guards).

## Dependency updates

Front-end (`npm`) and back-end (`dotnet`) dependencies are updated through normal pull requests. Run `make ci` after upgrading packages to confirm builds still pass.
