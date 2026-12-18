#!/usr/bin/env bash
# Print a JWT from the local API login endpoint (for curl or manual testing).
# Override defaults with API_URL, AUTH_USER, and AUTH_PASSWORD when needed.
set -euo pipefail

usage() {
  cat <<'EOF'
Usage: get-token.sh [--help]

Print a JWT from POST /api/v1/auth/login on the local API.
Use with curl: TOKEN=$(./scripts/get-token.sh) or make token.

Environment variables:
  API_URL        Base API URL (default: http://localhost:5000)
  AUTH_USER      Login username (default: admin)
  AUTH_PASSWORD  Login password (default: 123456789)

Requires the API to be running (make run-api). Calls GET /health first
(same liveness contract as health.sh and verify-stack.sh: HTTP 200, text/plain, body Healthy)
so unreachable hosts fail before POST /api/v1/auth/login.

Exit code 0 with JWT on stdout; 1 if liveness fails, the API is unreachable,
login fails, or the response does not contain a token.

Also available as: make token
EOF
}

if [[ "${1:-}" == "-h" || "${1:-}" == "--help" ]]; then
  usage
  exit 0
fi

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=defaults.sh
source "${SCRIPT_DIR}/defaults.sh"

LOGIN_ENDPOINT="${API_URL}/api/v1/auth/login"

if ! check_api_liveness; then
  exit 1
fi

login_body="$(printf '{"userName":"%s","password":"%s"}' "${AUTH_USER}" "${AUTH_PASSWORD}")"
login_response="$(curl -s -w $'\n%{http_code}' -X POST "${LOGIN_ENDPOINT}" \
  --connect-timeout 2 --max-time 10 \
  -H "Content-Type: application/json" \
  -d "${login_body}" || true)"
login_http_code="${login_response##*$'\n'}"
login_payload="${login_response%$'\n'*}"

if [[ "${login_http_code}" == "000" ]]; then
  echo "FAIL: Could not reach ${LOGIN_ENDPOINT} after GET /health succeeded" >&2
  exit 1
fi

if [[ "${login_http_code}" != "200" ]]; then
  echo "FAIL: Login returned HTTP ${login_http_code}" >&2
  echo "Response: ${login_payload}" >&2
  if [[ "${login_http_code}" == "401" ]]; then
    echo "Hint: Development login is case-sensitive (${AUTH_USER} / credentials in AuthService). Override AUTH_USER and AUTH_PASSWORD if needed; see docs/faq.md#is-the-development-login-case-sensitive." >&2
  fi
  exit 1
fi

token="$(echo "${login_payload}" | grep -o '"token":"[^"]*"' | cut -d'"' -f4 || true)"
if [[ -z "${token}" ]]; then
  echo "FAIL: Login succeeded but no token was found in the response" >&2
  exit 1
fi

echo "${token}"
