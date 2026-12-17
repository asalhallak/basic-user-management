#!/usr/bin/env bash
# Wait until the SQL Server docker compose service is healthy (or running without a healthcheck).
set -euo pipefail

usage() {
  cat <<'EOF'
Usage: wait-for-db.sh [--help]

Block until the local SQL Server container (docker compose service "db") is ready for connections:
  - healthy when docker-compose.yml defines a healthcheck
  - running when no healthcheck is configured

Fails immediately if the container is stopped or unhealthy.

Environment variables:
  WAIT_FOR_DB_ATTEMPTS  Max polls (default: 24)
  WAIT_FOR_DB_INTERVAL  Seconds between polls (default: 5)

Default wait budget: up to (ATTEMPTS - 1) * INTERVAL seconds between polls
(23 * 5 = 115s by default). Increase both vars on slow hosts — see docs/environment-variables.md.

Also invoked by: make migrate (before EF Core database update)

Exit code 0 when the db service is healthy or running without a healthcheck;
1 if the container is stopped, unhealthy, or polling times out.

See docs/database.md and docs/scripts.md.
EOF
}

if [[ "${1:-}" == "-h" || "${1:-}" == "--help" ]]; then
  usage
  exit 0
fi

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=defaults.sh
source "${SCRIPT_DIR}/defaults.sh"

MAX_ATTEMPTS="${WAIT_FOR_DB_ATTEMPTS:-24}"
INTERVAL="${WAIT_FOR_DB_INTERVAL:-5}"

echo "==> Waiting for SQL Server (docker compose)"

for ((i = 1; i <= MAX_ATTEMPTS; i++)); do
  db_health="$(db_container_health || true)"
  case "${db_health}" in
    healthy)
      echo "OK: db container is healthy"
      exit 0
      ;;
    running)
      echo "OK: db container is running"
      exit 0
      ;;
    stopped)
      echo "FAIL: SQL Server container 'db' is not running."
      echo "Start it with: docker compose up -d   (or: make db-up)"
      exit 1
      ;;
    unhealthy)
      echo "FAIL: db container is unhealthy."
      echo "Inspect logs with: make db-logs"
      exit 1
      ;;
    starting)
      echo "  poll ${i}/${MAX_ATTEMPTS}: health is starting..."
      ;;
    *)
      echo "  poll ${i}/${MAX_ATTEMPTS}: health is '${db_health}'..."
      ;;
  esac

  if [[ "${i}" -lt "${MAX_ATTEMPTS}" ]]; then
    sleep "${INTERVAL}"
  fi
done

max_wait="$(( (MAX_ATTEMPTS - 1) * INTERVAL ))"
echo "FAIL: timed out after ${MAX_ATTEMPTS} attempts (${INTERVAL}s apart; waited up to ~${max_wait}s)."
echo "Retry with a longer budget, for example: WAIT_FOR_DB_INTERVAL=10 WAIT_FOR_DB_ATTEMPTS=36 ./scripts/wait-for-db.sh"
echo "Check: docker compose ps && make db-logs"
exit 1
