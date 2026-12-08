# Shared defaults for scripts/ smoke helpers (`health.sh`, `get-token.sh`, `status.sh`,
# `verify-stack.sh`) and Makefile targets (`make health`, `make token`, `make status`, `make verify`).
# Override any value via the environment before invoking a script.
#
# Keep AUTH_USER and AUTH_PASSWORD aligned with AuthService.DevUserName and
# AuthService.DevPassword in UserManagementAPI/UserManagement.API/Services/AuthService.cs.

: "${API_URL:=http://localhost:5000}"
: "${AUTH_USER:=admin}"
: "${AUTH_PASSWORD:=123456789}"
: "${FRONTEND_URL:=http://localhost:4200}"

# Echo one of: stopped, healthy, starting, unhealthy, running (no healthcheck).
# Exit 0 only when the db service is running and healthy (or running without a healthcheck).
db_container_health() {
  if ! command -v docker >/dev/null 2>&1; then
    echo "stopped"
    return 1
  fi

  if ! docker compose ps --status running 2>/dev/null | grep -q 'db'; then
    echo "stopped"
    return 1
  fi

  local health=""
  health="$(docker compose ps --format '{{.Health}}' db 2>/dev/null | head -n1 || true)"

  case "${health}" in
    healthy)
      echo "healthy"
      return 0
      ;;
    starting)
      echo "starting"
      return 1
      ;;
    unhealthy)
      echo "unhealthy"
      return 1
      ;;
    "")
      echo "running"
      return 0
      ;;
    *)
      echo "${health}"
      return 1
      ;;
  esac
}