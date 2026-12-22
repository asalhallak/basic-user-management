# REST Client guide

Step-by-step instructions for exercising the API with [`api-examples.http`](api-examples.http) in VS Code or a JetBrains IDE. For response shapes, see [api-responses.md](api-responses.md).

For short answers on dev login defaults, refreshing JWTs after `401`, `make token` vs re-sending **Log in**, and `GET /health` vs smoke scripts, see [faq.md — default credentials](faq.md#where-are-the-default-login-credentials-defined), [faq.md — Authentication and users](faq.md#authentication-and-users), [faq.md — When should I run `make token`?](faq.md#when-should-i-run-make-token), and [faq.md — health vs status vs verify](faq.md#what-is-the-difference-between-make-health-make-status-and-make-verify).

## Prerequisites

1. Start the API: `make run-api` (listens on `http://localhost:5000`).
2. Install the **REST Client** extension:
   - **VS Code:** `humao.rest-client` (listed in [`.vscode/extensions.json`](../.vscode/extensions.json))
   - **JetBrains:** built-in HTTP Client (`.http` files work out of the box)

## Send your first request

1. Open [`api-examples.http`](api-examples.http) in the editor.
2. (Optional) Send **Health** above the login block when `make run-api` is active — expect HTTP `200`, `Content-Type: text/plain`, and a body exactly `Healthy` (same contract as `make health` and [api-responses.md — Health (liveness)](api-responses.md#health-liveness)). A `503` with body `Unhealthy` means a registered health check failed.
3. Click **Send Request** above the `### Log in` block (or use the shortcut shown in the editor gutter).
4. Confirm the response is `HTTP/1.1 200` with a JSON body containing `userName` and `token`.

The file uses REST Client variables so later requests can reuse the JWT automatically.

## How variables work

| Variable | Set in file | Purpose |
|----------|-------------|---------|
| `@apiOrigin` | Top of `api-examples.http` | API host (`http://localhost:5000`; used for `GET /health`) |
| `@baseUrl` | Top of `api-examples.http` | Versioned API root (`{{apiOrigin}}/api/v1`) |
| `@userName`, `@password` | Top of file | Default login credentials (must match `AuthService.DevUserName` / `DevPassword`; `DevCredentialsSyncTests` fails CI on drift) |
| `@token` | After login block | Captured from the login response |

The login request is named so the token can be extracted:

```http
# @name login
POST {{baseUrl}}/auth/login
...
```

The next line binds the JWT for all following requests:

```http
@token = {{login.response.body.token}}
```

Every protected request then includes:

```http
Authorization: Bearer {{token}}
```

Re-send **Log in** whenever the token expires (7-day lifetime; see [front-end-auth.md](front-end-auth.md#jwt-details)) or after restarting the API with a new `JwtSecret`.

## VS Code workspace settings

[`.vscode/settings.json`](../.vscode/settings.json) defines a shared `baseUrl` for REST Client environments. The examples file uses inline `@baseUrl` variables, so it works without selecting an environment. To point at a different host, change `@baseUrl` at the top of `api-examples.http` or override `rest-client.environmentVariables` in your user settings.

## Suggested request order

Work through the file top to bottom on a fresh database:

1. **Log in** — captures `@token`
2. **List users** — expect `200` and `[]` on an empty database
3. **Create a user** — note the `id` in the response body
4. **Get one user by ID** — replace `1` in the URL with the ID from step 3
5. **Update a user** — same ID substitution
6. **Delete a user** — same ID substitution

The file also includes negative tests at the bottom:

| Request | Expected status | What it verifies |
|---------|-----------------|------------------|
| Invalid login | `401` | Wrong password is rejected |
| Login with overlong `userName` or `password` | `400` | `[MaxLength(256)]` on `Credentials` (`@overlongLoginField` in the file) |
| Users without token | `401` | JWT protection is active |
| Users with invalid token | `401` | Malformed or wrong-signing-key bearer values are rejected |
| Users with expired dev JWT | `401` | Past `exp` (uses `@expiredDevToken` signed with the sample `JwtSecret`) |
| Users with wrong-signing-key dev JWT | `401` | Valid JWT structure but not signed with `JwtSecret` (`@wrongSecretDevToken`) |
| Users with `Basic` auth (`@basicAuthCredential`) | `401` | Only `Bearer` JWT is accepted on list, get-by-id, create, update, and delete |

## Tips

- **Replace placeholder IDs:** `GET`, `PUT`, and `DELETE` examples use `/users/1`. Use a real ID from **Create a user** or **List users**.
- **View formatted JSON:** VS Code opens responses in a split pane; use the preview toggle for readable JSON.
- **Parallel testing:** You can keep `api-examples.http` open while using `make token` and curl in a terminal—the approaches are independent.
- **API-only workflow:** Skip the Angular dev server; REST Client talks directly to the API.

## Troubleshooting

| Problem | Fix |
|---------|-----|
| Connection refused | Start the API with `make run-api` |
| `401` on protected routes after login | Re-send **Log in** to refresh `@token` |
| `Send Request` link missing | Install the REST Client extension and reload the editor |
| Wrong host or port | Update `@apiOrigin` / `@baseUrl` to match your running API |
| Health returns `200` but body is not `Healthy` | Compare the response to [api-responses.md — Health (liveness)](api-responses.md#health-liveness); local smoke scripts require the exact plain-text contract |
| Health returns `503` with `Unhealthy` | The host is up but a registered health check failed — see [faq.md](faq.md) and [README — Troubleshooting](../README.md#troubleshooting) |

For stack-wide checks, run `make status` (quick report) or `make verify-api` (automated smoke tests).

## Editing `api-examples.http`

Keep file variables aligned with the running API and shell scripts:

| What you change | Also update |
|-----------------|-------------|
| `@userName` / `@password` at the top of the file | `AuthService` dev credentials, `scripts/defaults.sh` `AUTH_*` values, and every doc path listed in `DevCredentialsSyncTests` |
| Comments or examples that describe `GET /health` | `HealthLiveness` in `UserManagement.API/Helpers/HealthLiveness.cs`, `scripts/defaults.sh` `HEALTH_LIVENESS_*` variables, and paths guarded by `HealthLivenessSyncTests` |

Run `make test-api` (or `make ci`) before opening a PR — sync guard failures print the files that drifted. Overview: [manual-testing.md — Documentation sync guards](manual-testing.md#documentation-sync-guards) and [ci-and-builds.md — Documentation sync guards](ci-and-builds.md#documentation-sync-guards).

## Related docs

- [api-examples.http](api-examples.http) — ready-made requests
- [api-responses.md](api-responses.md) — example JSON response bodies
- [quick-start.md](quick-start.md) — install and run the stack
- [README — API examples (HTTP Client)](../README.md#api-examples-http-client)
- [faq.md](faq.md) — REST Client / `api-examples.http` credentials, `make token`, and protected-route `401` pitfalls
