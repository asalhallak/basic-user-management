#!/usr/bin/env bash
# Run npm in front-end/ with OpenSSL legacy provider on Node 17+ (Angular 11).
set -euo pipefail

usage() {
  cat <<'EOF'
Usage: npm-front-end.sh [--help] <npm-subcommand> [args...]

Run npm in the front-end/ directory. When the local Node.js major version
differs from .nvmrc (default 16), sets NODE_OPTIONS=--openssl-legacy-provider
unless NODE_OPTIONS is already set — required for Angular 11 builds on Node 17+.

Examples:
  ./scripts/npm-front-end.sh run build
  ./scripts/npm-front-end.sh start
  ./scripts/npm-front-end.sh test -- --watch=false --browsers=ChromeHeadless
  ./scripts/npm-front-end.sh ci

Makefile: build-frontend, run-frontend, test-frontend, lint-frontend, and the front-end npm steps in ci.

See README.md#troubleshooting and docs/ci-and-builds.md.
EOF
}

if [[ "${1:-}" == "-h" || "${1:-}" == "--help" ]]; then
  usage
  exit 0
fi

if [[ $# -lt 1 ]]; then
  echo "FAIL: missing npm subcommand (e.g. run build). Try: npm-front-end.sh --help" >&2
  exit 1
fi

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "${SCRIPT_DIR}/.." && pwd)"

RECOMMENDED_NODE_MAJOR="16"
if [[ -f "${REPO_ROOT}/.nvmrc" ]]; then
  nvmrc_value="$(tr -d '[:space:]' < "${REPO_ROOT}/.nvmrc")"
  if [[ "${nvmrc_value}" =~ ^[0-9]+$ ]]; then
    RECOMMENDED_NODE_MAJOR="${nvmrc_value}"
  fi
fi

if [[ -z "${NODE_OPTIONS:-}" ]] && command -v node >/dev/null 2>&1; then
  node_major="$(node -e "console.log(process.versions.node.split('.')[0])" 2>/dev/null || true)"
  if [[ -n "${node_major}" && "${node_major}" != "${RECOMMENDED_NODE_MAJOR}" ]]; then
    export NODE_OPTIONS="--openssl-legacy-provider"
    echo "==> Node.js major ${node_major} (recommended: ${RECOMMENDED_NODE_MAJOR} per .nvmrc); using NODE_OPTIONS=${NODE_OPTIONS}"
  fi
fi

cd "${REPO_ROOT}/front-end"
exec npm "$@"