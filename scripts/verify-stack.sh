#!/usr/bin/env bash
# Quick smoke check for local development: database container, API JWT guard, auth login, authenticated users, and front end.
# Override defaults with API_URL, FRONTEND_URL, AUTH_USER, AUTH_PASSWORD, and SKIP_FRONTEND when needed.
set -euo pipefail

usage() {
  cat <<'EOF'
Usage: verify-stack.sh [--help]

Smoke-check the local stack:
  1. SQL Server container (docker compose)
  2. API liveness endpoint returns 200 with Content-Type text/plain and body Healthy (GET /health)
  3. API returns 401 without a JWT (GET /users)
  4. GET /users/{id} returns 401 without a JWT
  5. GET /users/{id} returns 401 with an invalid Bearer token
  6. GET /users/{id} returns 401 with an empty Bearer credential
  7. GET /users/{id} returns 401 with a whitespace-only Bearer credential
  8. GET /users/{id} returns 401 with a Basic Authorization scheme
  9. GET /users returns 401 with an invalid Bearer token
  10. GET /users returns 401 with an empty Bearer credential
  11. GET /users returns 401 with a whitespace-only Bearer credential
  12. GET /users returns 401 with a Basic Authorization scheme
  13. POST /users returns 401 without a JWT
  14. PUT /users/{id} returns 401 without a JWT
  15. DELETE /users/{id} returns 401 without a JWT
  16. POST /users returns 401 with an invalid Bearer token
  17. PUT /users/{id} returns 401 with an invalid Bearer token
  18. DELETE /users/{id} returns 401 with an invalid Bearer token
  19. POST /users returns 401 with an empty Bearer credential
  20. PUT /users/{id} returns 401 with an empty Bearer credential
  21. DELETE /users/{id} returns 401 with an empty Bearer credential
  22. POST /users returns 401 with a whitespace-only Bearer credential
  23. PUT /users/{id} returns 401 with a whitespace-only Bearer credential
  24. DELETE /users/{id} returns 401 with a whitespace-only Bearer credential
  25. POST /users returns 401 with a Basic Authorization scheme
  26. PUT /users/{id} returns 401 with a Basic Authorization scheme
  27. DELETE /users/{id} returns 401 with a Basic Authorization scheme
  28. Login with an empty userName returns 400
  29. Login with an empty password returns 400
  30. Login with a whitespace-only userName returns 400
  31. Login with a whitespace-only password returns 400
  32. Login with a wrong password returns 401
  33. Login with a wrong userName returns 401
  34. Login with valid credentials returns a JWT
  35. GET /users succeeds with the JWT
  36. GET /users/{id} returns 404 for a missing id with a valid JWT
  37. Angular dev server responds (unless skipped)

Environment variables:
  API_URL         Base API URL (default: http://localhost:5000)
  FRONTEND_URL    Angular dev server (default: http://localhost:4200)
  AUTH_USER       Login username (default: admin)
  AUTH_PASSWORD   Login password (default: 123456789)
  SKIP_FRONTEND   Set to 1 to skip the front-end check (API-only)

Also available as: make verify or make verify-api (SKIP_FRONTEND=1).

Exit code 0 when all checks pass; 1 on the first failure.
EOF
}

if [[ "${1:-}" == "-h" || "${1:-}" == "--help" ]]; then
  usage
  exit 0
fi

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=defaults.sh
source "${SCRIPT_DIR}/defaults.sh"

USERS_ENDPOINT="${API_URL}/api/v1/users"
LOGIN_ENDPOINT="${API_URL}/api/v1/auth/login"
HEALTH_ENDPOINT="${API_URL}/health"
basic_auth_credential="$(printf '%s:%s' "${AUTH_USER}" "${AUTH_PASSWORD}" | base64 -w 0 2>/dev/null || printf '%s:%s' "${AUTH_USER}" "${AUTH_PASSWORD}" | base64)"

echo "==> Database (docker compose)"
db_health="$(db_container_health || true)"
case "${db_health}" in
  healthy)
    echo "OK: db container is running (healthy)"
    ;;
  starting)
    echo "FAIL: db container is running but health check is still starting."
    echo "Wait until 'docker compose ps' shows healthy, then retry. See: make db-logs"
    exit 1
    ;;
  unhealthy)
    echo "FAIL: db container is unhealthy."
    echo "Inspect logs with: make db-logs"
    exit 1
    ;;
  running)
    echo "OK: db container is running"
    ;;
  stopped)
    echo "FAIL: SQL Server container 'db' is not running."
    echo "Start it with: docker compose up -d"
    exit 1
    ;;
  *)
    echo "FAIL: db container health is '${db_health}' (expected healthy)."
    exit 1
    ;;
esac

echo ""
echo "==> API liveness (${HEALTH_ENDPOINT})"
if ! check_api_liveness; then
  exit 1
fi
echo "OK: GET /health returned 200 with Content-Type text/plain and body 'Healthy' (API process is listening)"

echo ""
echo "==> API (${USERS_ENDPOINT})"
http_code="$(curl -s -o /dev/null -w "%{http_code}" "${USERS_ENDPOINT}" || true)"

if [[ "${http_code}" == "401" ]]; then
  echo "OK: API returned 401 without a token (JWT protection active)"
elif [[ "${http_code}" == "000" ]]; then
  echo "FAIL: Could not reach the API at ${API_URL}"
  echo "Start it with: cd UserManagementAPI/UserManagement.API && dotnet run"
  exit 1
else
  echo "WARN: Expected 401, got ${http_code}"
  exit 1
fi

echo ""
echo "==> API get user by id without JWT (${USERS_ENDPOINT}/1)"
get_by_id_no_token_code="$(curl -s -o /dev/null -w "%{http_code}" "${USERS_ENDPOINT}/1" || true)"

if [[ "${get_by_id_no_token_code}" == "401" ]]; then
  echo "OK: GET /users/1 returned 401 without a JWT"
elif [[ "${get_by_id_no_token_code}" == "000" ]]; then
  echo "FAIL: Could not reach the API at ${API_URL}"
  echo "Start it with: cd UserManagementAPI/UserManagement.API && dotnet run"
  exit 1
else
  echo "FAIL: Expected 401 for GET /users/1 without a JWT, got HTTP ${get_by_id_no_token_code}"
  exit 1
fi

echo ""
echo "==> API invalid Bearer token on get user by id (${USERS_ENDPOINT}/1)"
get_by_id_invalid_token_code="$(curl -s -o /dev/null -w "%{http_code}" "${USERS_ENDPOINT}/1" \
  -H "Authorization: Bearer not-a-valid-jwt" || true)"

if [[ "${get_by_id_invalid_token_code}" == "401" ]]; then
  echo "OK: GET /users/1 returned 401 for an invalid Bearer token"
elif [[ "${get_by_id_invalid_token_code}" == "000" ]]; then
  echo "FAIL: Could not reach the API at ${API_URL}"
  exit 1
else
  echo "FAIL: Expected 401 for GET /users/1 with invalid Bearer token, got HTTP ${get_by_id_invalid_token_code}"
  exit 1
fi

echo ""
echo "==> API empty Bearer token on get user by id (${USERS_ENDPOINT}/1)"
get_by_id_empty_token_code="$(curl -s -o /dev/null -w "%{http_code}" "${USERS_ENDPOINT}/1" \
  -H "Authorization: Bearer " || true)"

if [[ "${get_by_id_empty_token_code}" == "401" ]]; then
  echo "OK: GET /users/1 returned 401 for an empty Bearer credential"
elif [[ "${get_by_id_empty_token_code}" == "000" ]]; then
  echo "FAIL: Could not reach the API at ${API_URL}"
  exit 1
else
  echo "FAIL: Expected 401 for GET /users/1 with empty Bearer credential, got HTTP ${get_by_id_empty_token_code}"
  exit 1
fi

echo ""
echo "==> API whitespace-only Bearer token on get user by id (${USERS_ENDPOINT}/1)"
get_by_id_whitespace_token_code="$(curl -s -o /dev/null -w "%{http_code}" "${USERS_ENDPOINT}/1" \
  -H "Authorization: Bearer    " || true)"

if [[ "${get_by_id_whitespace_token_code}" == "401" ]]; then
  echo "OK: GET /users/1 returned 401 for a whitespace-only Bearer credential"
elif [[ "${get_by_id_whitespace_token_code}" == "000" ]]; then
  echo "FAIL: Could not reach the API at ${API_URL}"
  exit 1
else
  echo "FAIL: Expected 401 for GET /users/1 with whitespace-only Bearer credential, got HTTP ${get_by_id_whitespace_token_code}"
  exit 1
fi

echo ""
echo "==> API Basic Authorization scheme on get user by id (${USERS_ENDPOINT}/1)"
get_by_id_basic_auth_code="$(curl -s -o /dev/null -w "%{http_code}" "${USERS_ENDPOINT}/1" \
  -H "Authorization: Basic ${basic_auth_credential}" || true)"

if [[ "${get_by_id_basic_auth_code}" == "401" ]]; then
  echo "OK: GET /users/1 returned 401 for a Basic Authorization scheme (JWT Bearer required)"
elif [[ "${get_by_id_basic_auth_code}" == "000" ]]; then
  echo "FAIL: Could not reach the API at ${API_URL}"
  exit 1
else
  echo "FAIL: Expected 401 for GET /users/1 with Basic Authorization scheme, got HTTP ${get_by_id_basic_auth_code}"
  exit 1
fi

echo ""
echo "==> API invalid Bearer token (${USERS_ENDPOINT})"
invalid_token_code="$(curl -s -o /dev/null -w "%{http_code}" "${USERS_ENDPOINT}" \
  -H "Authorization: Bearer not-a-valid-jwt" || true)"

if [[ "${invalid_token_code}" == "401" ]]; then
  echo "OK: API returned 401 for an invalid Bearer token"
elif [[ "${invalid_token_code}" == "000" ]]; then
  echo "FAIL: Could not reach the API at ${API_URL}"
  exit 1
else
  echo "FAIL: Expected 401 for invalid Bearer token, got HTTP ${invalid_token_code}"
  exit 1
fi

echo ""
echo "==> API empty Bearer token (${USERS_ENDPOINT})"
empty_token_code="$(curl -s -o /dev/null -w "%{http_code}" "${USERS_ENDPOINT}" \
  -H "Authorization: Bearer " || true)"

if [[ "${empty_token_code}" == "401" ]]; then
  echo "OK: API returned 401 for an empty Bearer credential"
elif [[ "${empty_token_code}" == "000" ]]; then
  echo "FAIL: Could not reach the API at ${API_URL}"
  exit 1
else
  echo "FAIL: Expected 401 for empty Bearer credential, got HTTP ${empty_token_code}"
  exit 1
fi

echo ""
echo "==> API whitespace-only Bearer token (${USERS_ENDPOINT})"
whitespace_token_code="$(curl -s -o /dev/null -w "%{http_code}" "${USERS_ENDPOINT}" \
  -H "Authorization: Bearer    " || true)"

if [[ "${whitespace_token_code}" == "401" ]]; then
  echo "OK: API returned 401 for a whitespace-only Bearer credential"
elif [[ "${whitespace_token_code}" == "000" ]]; then
  echo "FAIL: Could not reach the API at ${API_URL}"
  exit 1
else
  echo "FAIL: Expected 401 for whitespace-only Bearer credential, got HTTP ${whitespace_token_code}"
  exit 1
fi

echo ""
echo "==> API Basic Authorization scheme (${USERS_ENDPOINT})"
basic_auth_code="$(curl -s -o /dev/null -w "%{http_code}" "${USERS_ENDPOINT}" \
  -H "Authorization: Basic ${basic_auth_credential}" || true)"

if [[ "${basic_auth_code}" == "401" ]]; then
  echo "OK: API returned 401 for a Basic Authorization scheme (JWT Bearer required)"
elif [[ "${basic_auth_code}" == "000" ]]; then
  echo "FAIL: Could not reach the API at ${API_URL}"
  exit 1
else
  echo "FAIL: Expected 401 for Basic Authorization scheme, got HTTP ${basic_auth_code}"
  exit 1
fi

echo ""
echo "==> API create user without JWT (${USERS_ENDPOINT})"
create_no_token_code="$(curl -s -o /dev/null -w "%{http_code}" -X POST "${USERS_ENDPOINT}" \
  -H "Content-Type: application/json" \
  -d '{"loginName":"__smoke-no-auth__","displayName":"Smoke No Auth"}' || true)"

if [[ "${create_no_token_code}" == "401" ]]; then
  echo "OK: POST /users returned 401 without a JWT"
elif [[ "${create_no_token_code}" == "000" ]]; then
  echo "FAIL: Could not reach the API at ${API_URL}"
  exit 1
else
  echo "FAIL: Expected 401 for POST /users without a JWT, got HTTP ${create_no_token_code}"
  exit 1
fi

echo ""
echo "==> API update user without JWT (${USERS_ENDPOINT}/1)"
update_no_token_code="$(curl -s -o /dev/null -w "%{http_code}" -X PUT "${USERS_ENDPOINT}/1" \
  -H "Content-Type: application/json" \
  -d '{"loginName":"__smoke-no-auth-update__","displayName":"Smoke No Auth Update"}' || true)"

if [[ "${update_no_token_code}" == "401" ]]; then
  echo "OK: PUT /users/1 returned 401 without a JWT"
elif [[ "${update_no_token_code}" == "000" ]]; then
  echo "FAIL: Could not reach the API at ${API_URL}"
  exit 1
else
  echo "FAIL: Expected 401 for PUT /users/1 without a JWT, got HTTP ${update_no_token_code}"
  exit 1
fi

echo ""
echo "==> API delete user without JWT (${USERS_ENDPOINT}/1)"
delete_no_token_code="$(curl -s -o /dev/null -w "%{http_code}" -X DELETE "${USERS_ENDPOINT}/1" || true)"

if [[ "${delete_no_token_code}" == "401" ]]; then
  echo "OK: DELETE /users/1 returned 401 without a JWT"
elif [[ "${delete_no_token_code}" == "000" ]]; then
  echo "FAIL: Could not reach the API at ${API_URL}"
  exit 1
else
  echo "FAIL: Expected 401 for DELETE /users/1 without a JWT, got HTTP ${delete_no_token_code}"
  exit 1
fi

echo ""
echo "==> API create user with invalid Bearer token (${USERS_ENDPOINT})"
create_invalid_token_code="$(curl -s -o /dev/null -w "%{http_code}" -X POST "${USERS_ENDPOINT}" \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer not-a-valid-jwt" \
  -d '{"loginName":"__smoke-invalid-jwt__","displayName":"Smoke Invalid JWT"}' || true)"

if [[ "${create_invalid_token_code}" == "401" ]]; then
  echo "OK: POST /users returned 401 for an invalid Bearer token"
elif [[ "${create_invalid_token_code}" == "000" ]]; then
  echo "FAIL: Could not reach the API at ${API_URL}"
  exit 1
else
  echo "FAIL: Expected 401 for POST /users with invalid Bearer token, got HTTP ${create_invalid_token_code}"
  exit 1
fi

echo ""
echo "==> API update user with invalid Bearer token (${USERS_ENDPOINT}/1)"
update_invalid_token_code="$(curl -s -o /dev/null -w "%{http_code}" -X PUT "${USERS_ENDPOINT}/1" \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer not-a-valid-jwt" \
  -d '{"loginName":"__smoke-invalid-jwt-update__","displayName":"Smoke Invalid JWT Update"}' || true)"

if [[ "${update_invalid_token_code}" == "401" ]]; then
  echo "OK: PUT /users/1 returned 401 for an invalid Bearer token"
elif [[ "${update_invalid_token_code}" == "000" ]]; then
  echo "FAIL: Could not reach the API at ${API_URL}"
  exit 1
else
  echo "FAIL: Expected 401 for PUT /users/1 with invalid Bearer token, got HTTP ${update_invalid_token_code}"
  exit 1
fi

echo ""
echo "==> API delete user with invalid Bearer token (${USERS_ENDPOINT}/1)"
delete_invalid_token_code="$(curl -s -o /dev/null -w "%{http_code}" -X DELETE "${USERS_ENDPOINT}/1" \
  -H "Authorization: Bearer not-a-valid-jwt" || true)"

if [[ "${delete_invalid_token_code}" == "401" ]]; then
  echo "OK: DELETE /users/1 returned 401 for an invalid Bearer token"
elif [[ "${delete_invalid_token_code}" == "000" ]]; then
  echo "FAIL: Could not reach the API at ${API_URL}"
  exit 1
else
  echo "FAIL: Expected 401 for DELETE /users/1 with invalid Bearer token, got HTTP ${delete_invalid_token_code}"
  exit 1
fi

echo ""
echo "==> API create user with empty Bearer credential (${USERS_ENDPOINT})"
create_empty_token_code="$(curl -s -o /dev/null -w "%{http_code}" -X POST "${USERS_ENDPOINT}" \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer " \
  -d '{"loginName":"__smoke-empty-jwt__","displayName":"Smoke Empty JWT"}' || true)"

if [[ "${create_empty_token_code}" == "401" ]]; then
  echo "OK: POST /users returned 401 for an empty Bearer credential"
elif [[ "${create_empty_token_code}" == "000" ]]; then
  echo "FAIL: Could not reach the API at ${API_URL}"
  exit 1
else
  echo "FAIL: Expected 401 for POST /users with empty Bearer credential, got HTTP ${create_empty_token_code}"
  exit 1
fi

echo ""
echo "==> API update user with empty Bearer credential (${USERS_ENDPOINT}/1)"
update_empty_token_code="$(curl -s -o /dev/null -w "%{http_code}" -X PUT "${USERS_ENDPOINT}/1" \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer " \
  -d '{"loginName":"__smoke-empty-jwt-update__","displayName":"Smoke Empty JWT Update"}' || true)"

if [[ "${update_empty_token_code}" == "401" ]]; then
  echo "OK: PUT /users/1 returned 401 for an empty Bearer credential"
elif [[ "${update_empty_token_code}" == "000" ]]; then
  echo "FAIL: Could not reach the API at ${API_URL}"
  exit 1
else
  echo "FAIL: Expected 401 for PUT /users/1 with empty Bearer credential, got HTTP ${update_empty_token_code}"
  exit 1
fi

echo ""
echo "==> API delete user with empty Bearer credential (${USERS_ENDPOINT}/1)"
delete_empty_token_code="$(curl -s -o /dev/null -w "%{http_code}" -X DELETE "${USERS_ENDPOINT}/1" \
  -H "Authorization: Bearer " || true)"

if [[ "${delete_empty_token_code}" == "401" ]]; then
  echo "OK: DELETE /users/1 returned 401 for an empty Bearer credential"
elif [[ "${delete_empty_token_code}" == "000" ]]; then
  echo "FAIL: Could not reach the API at ${API_URL}"
  exit 1
else
  echo "FAIL: Expected 401 for DELETE /users/1 with empty Bearer credential, got HTTP ${delete_empty_token_code}"
  exit 1
fi

echo ""
echo "==> API create user with whitespace-only Bearer credential (${USERS_ENDPOINT})"
create_whitespace_token_code="$(curl -s -o /dev/null -w "%{http_code}" -X POST "${USERS_ENDPOINT}" \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer    " \
  -d '{"loginName":"__smoke-whitespace-jwt__","displayName":"Smoke Whitespace JWT"}' || true)"

if [[ "${create_whitespace_token_code}" == "401" ]]; then
  echo "OK: POST /users returned 401 for a whitespace-only Bearer credential"
elif [[ "${create_whitespace_token_code}" == "000" ]]; then
  echo "FAIL: Could not reach the API at ${API_URL}"
  exit 1
else
  echo "FAIL: Expected 401 for POST /users with whitespace-only Bearer credential, got HTTP ${create_whitespace_token_code}"
  exit 1
fi

echo ""
echo "==> API update user with whitespace-only Bearer credential (${USERS_ENDPOINT}/1)"
update_whitespace_token_code="$(curl -s -o /dev/null -w "%{http_code}" -X PUT "${USERS_ENDPOINT}/1" \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer    " \
  -d '{"loginName":"__smoke-whitespace-jwt-update__","displayName":"Smoke Whitespace JWT Update"}' || true)"

if [[ "${update_whitespace_token_code}" == "401" ]]; then
  echo "OK: PUT /users/1 returned 401 for a whitespace-only Bearer credential"
elif [[ "${update_whitespace_token_code}" == "000" ]]; then
  echo "FAIL: Could not reach the API at ${API_URL}"
  exit 1
else
  echo "FAIL: Expected 401 for PUT /users/1 with whitespace-only Bearer credential, got HTTP ${update_whitespace_token_code}"
  exit 1
fi

echo ""
echo "==> API delete user with whitespace-only Bearer credential (${USERS_ENDPOINT}/1)"
delete_whitespace_token_code="$(curl -s -o /dev/null -w "%{http_code}" -X DELETE "${USERS_ENDPOINT}/1" \
  -H "Authorization: Bearer    " || true)"

if [[ "${delete_whitespace_token_code}" == "401" ]]; then
  echo "OK: DELETE /users/1 returned 401 for a whitespace-only Bearer credential"
elif [[ "${delete_whitespace_token_code}" == "000" ]]; then
  echo "FAIL: Could not reach the API at ${API_URL}"
  exit 1
else
  echo "FAIL: Expected 401 for DELETE /users/1 with whitespace-only Bearer credential, got HTTP ${delete_whitespace_token_code}"
  exit 1
fi

echo ""
echo "==> API Basic Authorization scheme on create user (${USERS_ENDPOINT})"
create_basic_auth_code="$(curl -s -o /dev/null -w "%{http_code}" -X POST "${USERS_ENDPOINT}" \
  -H "Content-Type: application/json" \
  -H "Authorization: Basic ${basic_auth_credential}" \
  -d '{"loginName":"__smoke-basic-auth__","displayName":"Smoke Basic Auth"}' || true)"

if [[ "${create_basic_auth_code}" == "401" ]]; then
  echo "OK: POST /users returned 401 for a Basic Authorization scheme (JWT Bearer required)"
elif [[ "${create_basic_auth_code}" == "000" ]]; then
  echo "FAIL: Could not reach the API at ${API_URL}"
  exit 1
else
  echo "FAIL: Expected 401 for POST /users with Basic Authorization scheme, got HTTP ${create_basic_auth_code}"
  exit 1
fi

echo ""
echo "==> API Basic Authorization scheme on update user (${USERS_ENDPOINT}/1)"
update_basic_auth_code="$(curl -s -o /dev/null -w "%{http_code}" -X PUT "${USERS_ENDPOINT}/1" \
  -H "Content-Type: application/json" \
  -H "Authorization: Basic ${basic_auth_credential}" \
  -d '{"loginName":"__smoke-basic-auth-update__","displayName":"Smoke Basic Auth Update"}' || true)"

if [[ "${update_basic_auth_code}" == "401" ]]; then
  echo "OK: PUT /users/1 returned 401 for a Basic Authorization scheme (JWT Bearer required)"
elif [[ "${update_basic_auth_code}" == "000" ]]; then
  echo "FAIL: Could not reach the API at ${API_URL}"
  exit 1
else
  echo "FAIL: Expected 401 for PUT /users/1 with Basic Authorization scheme, got HTTP ${update_basic_auth_code}"
  exit 1
fi

echo ""
echo "==> API Basic Authorization scheme on delete user (${USERS_ENDPOINT}/1)"
delete_basic_auth_code="$(curl -s -o /dev/null -w "%{http_code}" -X DELETE "${USERS_ENDPOINT}/1" \
  -H "Authorization: Basic ${basic_auth_credential}" || true)"

if [[ "${delete_basic_auth_code}" == "401" ]]; then
  echo "OK: DELETE /users/1 returned 401 for a Basic Authorization scheme (JWT Bearer required)"
elif [[ "${delete_basic_auth_code}" == "000" ]]; then
  echo "FAIL: Could not reach the API at ${API_URL}"
  exit 1
else
  echo "FAIL: Expected 401 for DELETE /users/1 with Basic Authorization scheme, got HTTP ${delete_basic_auth_code}"
  exit 1
fi

echo ""
echo "==> Auth login empty userName (${LOGIN_ENDPOINT})"
empty_username_body="$(printf '{"userName":"","password":"%s"}' "${AUTH_PASSWORD}")"
empty_username_response="$(curl -s -w $'\n%{http_code}' -X POST "${LOGIN_ENDPOINT}" \
  -H "Content-Type: application/json" \
  -d "${empty_username_body}" || true)"
empty_username_http_code="${empty_username_response##*$'\n'}"

if [[ "${empty_username_http_code}" == "400" ]]; then
  echo "OK: Login returned 400 for empty userName"
elif [[ "${empty_username_http_code}" == "000" ]]; then
  echo "FAIL: Could not reach the login endpoint at ${LOGIN_ENDPOINT}"
  exit 1
else
  echo "FAIL: Expected 400 for empty userName, got HTTP ${empty_username_http_code}"
  exit 1
fi

echo ""
echo "==> Auth login empty password (${LOGIN_ENDPOINT})"
empty_password_body="$(printf '{"userName":"%s","password":""}' "${AUTH_USER}")"
empty_password_response="$(curl -s -w $'\n%{http_code}' -X POST "${LOGIN_ENDPOINT}" \
  -H "Content-Type: application/json" \
  -d "${empty_password_body}" || true)"
empty_password_http_code="${empty_password_response##*$'\n'}"

if [[ "${empty_password_http_code}" == "400" ]]; then
  echo "OK: Login returned 400 for empty password"
elif [[ "${empty_password_http_code}" == "000" ]]; then
  echo "FAIL: Could not reach the login endpoint at ${LOGIN_ENDPOINT}"
  exit 1
else
  echo "FAIL: Expected 400 for empty password, got HTTP ${empty_password_http_code}"
  exit 1
fi

echo ""
echo "==> Auth login whitespace-only userName (${LOGIN_ENDPOINT})"
whitespace_username_body="$(printf '{"userName":"   ","password":"%s"}' "${AUTH_PASSWORD}")"
whitespace_username_response="$(curl -s -w $'\n%{http_code}' -X POST "${LOGIN_ENDPOINT}" \
  -H "Content-Type: application/json" \
  -d "${whitespace_username_body}" || true)"
whitespace_username_http_code="${whitespace_username_response##*$'\n'}"

if [[ "${whitespace_username_http_code}" == "400" ]]; then
  echo "OK: Login returned 400 for whitespace-only userName"
elif [[ "${whitespace_username_http_code}" == "000" ]]; then
  echo "FAIL: Could not reach the login endpoint at ${LOGIN_ENDPOINT}"
  exit 1
else
  echo "FAIL: Expected 400 for whitespace-only userName, got HTTP ${whitespace_username_http_code}"
  exit 1
fi

echo ""
echo "==> Auth login whitespace-only password (${LOGIN_ENDPOINT})"
whitespace_password_body="$(printf '{"userName":"%s","password":"   "}' "${AUTH_USER}")"
whitespace_password_response="$(curl -s -w $'\n%{http_code}' -X POST "${LOGIN_ENDPOINT}" \
  -H "Content-Type: application/json" \
  -d "${whitespace_password_body}" || true)"
whitespace_password_http_code="${whitespace_password_response##*$'\n'}"

if [[ "${whitespace_password_http_code}" == "400" ]]; then
  echo "OK: Login returned 400 for whitespace-only password"
elif [[ "${whitespace_password_http_code}" == "000" ]]; then
  echo "FAIL: Could not reach the login endpoint at ${LOGIN_ENDPOINT}"
  exit 1
else
  echo "FAIL: Expected 400 for whitespace-only password, got HTTP ${whitespace_password_http_code}"
  exit 1
fi

echo ""
echo "==> Auth login invalid credentials (${LOGIN_ENDPOINT})"
invalid_login_body="$(printf '{"userName":"%s","password":"wrong-password"}' "${AUTH_USER}")"
invalid_login_response="$(curl -s -w $'\n%{http_code}' -X POST "${LOGIN_ENDPOINT}" \
  -H "Content-Type: application/json" \
  -d "${invalid_login_body}" || true)"
invalid_login_http_code="${invalid_login_response##*$'\n'}"

if [[ "${invalid_login_http_code}" == "401" ]]; then
  echo "OK: Login returned 401 for invalid password"
elif [[ "${invalid_login_http_code}" == "000" ]]; then
  echo "FAIL: Could not reach the login endpoint at ${LOGIN_ENDPOINT}"
  exit 1
else
  echo "FAIL: Expected 401 for invalid password, got HTTP ${invalid_login_http_code}"
  exit 1
fi

echo ""
echo "==> Auth login wrong userName (${LOGIN_ENDPOINT})"
invalid_username_body="$(printf '{"userName":"%s","password":"%s"}' "__invalid-smoke-user__" "${AUTH_PASSWORD}")"
invalid_username_response="$(curl -s -w $'\n%{http_code}' -X POST "${LOGIN_ENDPOINT}" \
  -H "Content-Type: application/json" \
  -d "${invalid_username_body}" || true)"
invalid_username_http_code="${invalid_username_response##*$'\n'}"

if [[ "${invalid_username_http_code}" == "401" ]]; then
  echo "OK: Login returned 401 for invalid userName"
elif [[ "${invalid_username_http_code}" == "000" ]]; then
  echo "FAIL: Could not reach the login endpoint at ${LOGIN_ENDPOINT}"
  exit 1
else
  echo "FAIL: Expected 401 for invalid userName, got HTTP ${invalid_username_http_code}"
  exit 1
fi

echo ""
echo "==> Auth login (${LOGIN_ENDPOINT})"
login_body="$(printf '{"userName":"%s","password":"%s"}' "${AUTH_USER}" "${AUTH_PASSWORD}")"
login_response="$(curl -s -w $'\n%{http_code}' -X POST "${LOGIN_ENDPOINT}" \
  -H "Content-Type: application/json" \
  -d "${login_body}" || true)"
login_http_code="${login_response##*$'\n'}"
login_payload="${login_response%$'\n'*}"

if [[ "${login_http_code}" == "200" ]] && echo "${login_payload}" | grep -q '"token"'; then
  echo "OK: Login returned 200 with a JWT"
  token="$(echo "${login_payload}" | grep -o '"token":"[^"]*"' | cut -d'"' -f4)"
elif [[ "${login_http_code}" == "000" ]]; then
  echo "FAIL: Could not reach the login endpoint at ${LOGIN_ENDPOINT}"
  exit 1
else
  echo "FAIL: Expected 200 with a token, got HTTP ${login_http_code}"
  echo "Response: ${login_payload}"
  exit 1
fi

echo ""
echo "==> Authenticated users (${USERS_ENDPOINT})"
auth_code="$(curl -s -o /dev/null -w "%{http_code}" "${USERS_ENDPOINT}" \
  -H "Authorization: Bearer ${token}" || true)"

if [[ "${auth_code}" == "200" ]]; then
  echo "OK: GET /users returned 200 with a valid JWT"
elif [[ "${auth_code}" == "000" ]]; then
  echo "FAIL: Could not reach the users endpoint at ${USERS_ENDPOINT}"
  exit 1
else
  echo "FAIL: Expected 200 with a valid token, got HTTP ${auth_code}"
  exit 1
fi

echo ""
echo "==> Missing user by id (${USERS_ENDPOINT}/99999)"
missing_id_code="$(curl -s -o /dev/null -w "%{http_code}" "${USERS_ENDPOINT}/99999" \
  -H "Authorization: Bearer ${token}" || true)"

if [[ "${missing_id_code}" == "404" ]]; then
  echo "OK: GET /users/99999 returned 404 with a valid JWT"
elif [[ "${missing_id_code}" == "000" ]]; then
  echo "FAIL: Could not reach the users endpoint at ${USERS_ENDPOINT}"
  exit 1
else
  echo "FAIL: Expected 404 for missing user id, got HTTP ${missing_id_code}"
  exit 1
fi

if [[ "${SKIP_FRONTEND:-0}" == "1" ]]; then
  echo ""
  echo "==> Front end (skipped; SKIP_FRONTEND=1)"
else
  echo ""
  echo "==> Front end (${FRONTEND_URL})"
  frontend_code="$(curl -s -o /dev/null -w "%{http_code}" "${FRONTEND_URL}" || true)"

  if [[ "${frontend_code}" == "200" ]]; then
    echo "OK: Front end returned 200"
  elif [[ "${frontend_code}" == "000" ]]; then
    echo "FAIL: Could not reach the front end at ${FRONTEND_URL}"
    echo "Start it with: cd front-end && npm start"
    exit 1
  else
    echo "WARN: Expected 200, got ${frontend_code}"
    exit 1
  fi
fi

echo ""
echo "All checks passed."
