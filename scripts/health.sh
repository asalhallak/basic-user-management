#!/usr/bin/env bash
# Ping GET /health on the local API (liveness; no JWT required).
set -euo pipefail

usage() {
  cat <<'EOF'
Usage: health.sh [--help]

Call GET /health on the local API and print the response body to stdout.
Useful for a quick liveness check before longer smoke tests.

Environment variables:
  API_URL                        Base API URL (default: http://localhost:5000)
  HEALTH_LIVENESS_HEALTHY_BODY     Expected liveness body on HTTP 200 (default: Healthy)
  HEALTH_LIVENESS_UNHEALTHY_BODY   Recognized body on HTTP 503 when checks fail (default: Unhealthy)
  HEALTH_LIVENESS_CONTENT_TYPE     Expected Content-Type prefix (default: text/plain)

Exit code 0 when GET /health matches the HEALTH_LIVENESS_* contract; 1 otherwise
(degraded liveness returns HTTP 503 with body Unhealthy — see docs/api-responses.md#health-liveness).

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

if ! check_api_liveness; then
  exit 1
fi

printf '%s\n' "${HEALTH_LIVENESS_HEALTHY_BODY}"