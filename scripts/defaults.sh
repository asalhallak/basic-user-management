# Shared defaults for scripts/ smoke helpers (`health.sh`, `get-token.sh`, `status.sh`,
# `verify-stack.sh`) and Makefile targets (`make health`, `make token`, `make status`, `make verify`).
# Override any value via the environment before invoking a script.
#
# Keep AUTH_USER and AUTH_PASSWORD aligned with AuthService.DevUserName and
# AuthService.DevPassword in UserManagementAPI/UserManagement.API/Services/AuthService.cs,
# docs/api-examples.http (@userName / @password), docs/environment-variables.md (AUTH_* table and
# hardcoded login row), docs/onboarding.md and docs/day-2-workflows.md (inline dev login sentence),
# docs/manual-testing.md (UI walkthrough login row), docs/front-end-login-register.md
# (login page credentials sentence and manual-testing login step), docs/front-end-users.md
# (manual-testing login step), docs/scripts.md (get-token default credentials sentence),
# docs/glossary.md (login credentials row),
# DevCredentialsSyncTests, and HealthLivenessSyncTests.
#
# HEALTH_LIVENESS_* mirror UserManagement.API/Helpers/HealthLiveness.cs (HealthyBody, UnhealthyBody, ContentType).

: "${API_URL:=http://localhost:5000}"
: "${AUTH_USER:=admin}"
: "${AUTH_PASSWORD:=123456789}"
: "${FRONTEND_URL:=http://localhost:4200}"
: "${HEALTH_LIVENESS_HEALTHY_BODY:=Healthy}"
: "${HEALTH_LIVENESS_UNHEALTHY_BODY:=Unhealthy}"
: "${HEALTH_LIVENESS_CONTENT_TYPE:=text/plain}"

# Allow callers to pass base URLs with a trailing slash without producing paths like //health.
while [[ "${API_URL}" == */ ]]; do
  API_URL="${API_URL%/}"
done
while [[ "${FRONTEND_URL}" == */ ]]; do
  FRONTEND_URL="${FRONTEND_URL%/}"
done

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

# Assert GET /health returns HTTP 200, Content-Type text/plain, and body exactly "Healthy".
# Uses API_URL. Prints failure details to stderr; prints nothing on success.
check_api_liveness() {
  local endpoint="${API_URL}/health"
  local header_file
  header_file="$(mktemp)"
  # shellcheck disable=SC2064
  trap "rm -f '${header_file}'" RETURN

  local response http_code body content_type
  # Fail fast when the API is stopped (status.sh probes use the same connect/max timeouts).
  response="$(curl -s -D "${header_file}" -w $'\n%{http_code}' \
    --connect-timeout 2 --max-time 10 "${endpoint}" || true)"
  http_code="$(echo "${response}" | tail -n1)"
  body="$(echo "${response}" | sed '$d')"
  content_type="$(awk 'BEGIN{IGNORECASE=1} /^Content-Type:/ {sub(/\r$/,"",$0); sub(/^Content-Type:[[:space:]]*/,"",$0); print $0; exit}' "${header_file}" 2>/dev/null || true)"

  if [[ "${http_code}" == "000" || -z "${http_code}" ]]; then
    echo "FAIL: Could not reach the API at ${API_URL}" >&2
    echo "Start it with: make run-api" >&2
    return 1
  fi

  if [[ "${http_code}" != "200" ]]; then
    if [[ "${http_code}" == "503" && "${body}" == "${HEALTH_LIVENESS_UNHEALTHY_BODY}" ]]; then
      echo "FAIL: GET /health returned HTTP 503 with body ${HEALTH_LIVENESS_UNHEALTHY_BODY} (registered health checks failed)" >&2
      echo "See docs/api-responses.md#health-liveness and confirm dependencies such as SQL Server" >&2
    else
      echo "FAIL: GET /health returned HTTP ${http_code} (expected 200)" >&2
      if [[ -n "${body}" ]]; then
        echo "Response body: ${body}" >&2
      fi
    fi
    return 1
  fi

  if [[ "${content_type}" != "${HEALTH_LIVENESS_CONTENT_TYPE}"* ]]; then
    echo "FAIL: GET /health returned Content-Type '${content_type}' (expected ${HEALTH_LIVENESS_CONTENT_TYPE})" >&2
    return 1
  fi

  if [[ "${body}" != "${HEALTH_LIVENESS_HEALTHY_BODY}" ]]; then
    if [[ -z "${body}" ]]; then
      echo "FAIL: GET /health returned an empty body (expected '${HEALTH_LIVENESS_HEALTHY_BODY}')" >&2
    else
      echo "FAIL: GET /health returned body '${body}' (expected '${HEALTH_LIVENESS_HEALTHY_BODY}')" >&2
    fi
    return 1
  fi

  return 0
}