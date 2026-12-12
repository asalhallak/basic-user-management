#!/usr/bin/env bash
# Show whether local stack services are running (informational; always exits 0).
# Override API_URL and FRONTEND_URL when services run on non-default ports.
set -euo pipefail

usage() {
  cat <<'EOF'
Usage: status.sh [--help]

Print a quick status report for the local development stack:
  - SQL Server container (docker compose)
  - API reachability
  - Angular dev server reachability

Environment variables:
  API_URL       Base API URL (default: http://localhost:5000)
  FRONTEND_URL  Angular dev server (default: http://localhost:4200)

Also available as: make status

After fixing anything that shows stopped or not reachable, run:
  make health        # API liveness only (fails on error; same GET /health contract as verify)
  make verify        # full stack smoke test (fails on error)
  make verify-api    # API-only (SKIP_FRONTEND=1; no Angular dev server)
EOF
}

if [[ "${1:-}" == "-h" || "${1:-}" == "--help" ]]; then
  usage
  exit 0
fi

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=defaults.sh
source "${SCRIPT_DIR}/defaults.sh"
HEALTH_ENDPOINT="${API_URL}/health"
USERS_ENDPOINT="${API_URL}/api/v1/users"

http_code() {
  local code
  code="$(curl -s -o /dev/null -w "%{http_code}" \
    --connect-timeout 2 --max-time 10 "$1" 2>/dev/null || true)"
  if [[ -z "${code}" || "${code}" == "000" ]]; then
    echo "000"
  else
    echo "${code}"
  fi
}

echo "==> Local stack status"
echo ""

db_health="$(db_container_health || true)"
case "${db_health}" in
  healthy)
    echo "  Database (docker)   running (healthy)"
    ;;
  starting)
    echo "  Database (docker)   running (health: starting)  (wait, then: make migrate)"
    ;;
  unhealthy)
    echo "  Database (docker)   running (health: unhealthy)  (see: make db-logs)"
    ;;
  running)
    echo "  Database (docker)   running"
    ;;
  stopped)
    echo "  Database (docker)   stopped  (start: make db-up)"
    ;;
  *)
    echo "  Database (docker)   running (health: ${db_health})"
    ;;
esac

if check_api_liveness 2>/dev/null; then
  echo "  API (${API_URL})  up (GET /health: Healthy)"
else
  health_code="$(http_code "${HEALTH_ENDPOINT}")"
  if [[ "${health_code}" == "200" ]]; then
    echo "  API (${API_URL})  reachable but GET /health is not Healthy (run: make health for details)"
  else
    api_code="$(http_code "${USERS_ENDPOINT}")"
    if [[ "${api_code}" == "401" ]]; then
      echo "  API (${API_URL})  up (401 without token; GET /health returned ${health_code})"
    elif [[ "${api_code}" == "000" ]]; then
      echo "  API (${API_URL})  not reachable  (start: make run-api)"
    else
      echo "  API (${API_URL})  HTTP ${api_code}"
    fi
  fi
fi

frontend_code="$(http_code "${FRONTEND_URL}")"
if [[ "${frontend_code}" == "200" ]]; then
  echo "  Front end (${FRONTEND_URL})  up"
elif [[ "${frontend_code}" == "000" ]]; then
  echo "  Front end (${FRONTEND_URL})  not reachable  (start: make run-frontend)"
else
  echo "  Front end (${FRONTEND_URL})  HTTP ${frontend_code}"
fi

echo ""
echo "Next: make health (API liveness), make verify (full stack), or make verify-api (API-only) for checks that fail on error."
