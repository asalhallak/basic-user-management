#!/usr/bin/env bash
# Ping GET /health on the local API (liveness; no JWT required).
set -euo pipefail

usage() {
  cat <<'EOF'
Usage: health.sh [--help]

Call GET /health on the local API and print the response body to stdout.
Useful for a quick liveness check before longer smoke tests.

Environment variables:
  API_URL   Base API URL (default: http://localhost:5000)

Exit code 0 when HTTP 200, Content-Type is text/plain, and body is exactly Healthy; 1 otherwise.

Also available as: make health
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
header_file="$(mktemp)"
trap 'rm -f "${header_file}"' EXIT

response="$(curl -s -D "${header_file}" -w $'\n%{http_code}' "${HEALTH_ENDPOINT}" || true)"
http_code="$(echo "${response}" | tail -n1)"
body="$(echo "${response}" | sed '$d')"
content_type="$(awk 'BEGIN{IGNORECASE=1} /^Content-Type:/ {sub(/\r$/,"",$0); sub(/^Content-Type:[[:space:]]*/,"",$0); print $0; exit}' "${header_file}" 2>/dev/null || true)"

if [[ "${http_code}" == "000" || -z "${http_code}" ]]; then
  echo "FAIL: Could not reach the API at ${API_URL}" >&2
  echo "Start it with: make run-api" >&2
  exit 1
fi

if [[ "${http_code}" != "200" ]]; then
  echo "FAIL: GET /health returned HTTP ${http_code} (expected 200)" >&2
  exit 1
fi

if [[ "${content_type}" != text/plain* ]]; then
  echo "FAIL: GET /health returned Content-Type '${content_type}' (expected text/plain)" >&2
  exit 1
fi

if [[ "${body}" != "Healthy" ]]; then
  if [[ -z "${body}" ]]; then
    echo "FAIL: GET /health returned an empty body (expected 'Healthy')" >&2
  else
    echo "FAIL: GET /health returned body '${body}' (expected 'Healthy')" >&2
  fi
  exit 1
fi

printf '%s\n' "${body}"