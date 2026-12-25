#!/usr/bin/env bash
# Verify local prerequisites listed in README.md before starting development.
set -euo pipefail

usage() {
  cat <<'EOF'
Usage: check-deps.sh [--help]

Verify that Docker (with the Compose V2 plugin), .NET SDK, Node.js, npm, and curl are available.
Warns when the .NET SDK is below 3.1 or Node.js major version differs from .nvmrc (see CI).
Also reports whether the optional dotnet-ef global tool is installed.

Exit code 0 when all required tools are present; 1 otherwise.

Also available as: make check-deps

See README.md#prerequisites and docs/README.md for setup guidance.
EOF
}

if [[ "${1:-}" == "-h" || "${1:-}" == "--help" ]]; then
  usage
  exit 0
fi

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "${SCRIPT_DIR}/.." && pwd)"

# Keep Node version warnings aligned with .nvmrc (single source of truth for local dev).
RECOMMENDED_NODE_MAJOR="16"
if [[ -f "${REPO_ROOT}/.nvmrc" ]]; then
  nvmrc_value="$(tr -d '[:space:]' < "${REPO_ROOT}/.nvmrc")"
  if [[ "${nvmrc_value}" =~ ^[0-9]+$ ]]; then
    RECOMMENDED_NODE_MAJOR="${nvmrc_value}"
  fi
fi

fail=0

require() {
  local label="$1"
  local cmd="$2"
  local version_cmd="${3:-}"

  if command -v "${cmd}" >/dev/null 2>&1; then
    if [[ -n "${version_cmd}" ]]; then
      echo "OK: ${label} ($(${version_cmd} 2>/dev/null | head -n1))"
    else
      echo "OK: ${label}"
    fi
  else
    echo "FAIL: ${label} not found (expected '${cmd}' on PATH)"
    fail=1
  fi
}

echo "==> Required tools"
require "Docker" docker "docker --version"
if command -v docker >/dev/null 2>&1; then
  if docker compose version >/dev/null 2>&1; then
    compose_version="$(docker compose version 2>/dev/null | head -n1)"
    echo "OK: Docker Compose (${compose_version})"
  else
    echo "FAIL: 'docker compose' not available (Makefile and scripts require the Compose V2 plugin)"
    echo "      Install Docker Desktop or the docker-compose-plugin package."
    echo "      The standalone 'docker-compose' binary is not used in this repository."
    fail=1
  fi
fi
require ".NET SDK" dotnet "dotnet --version"
require "Node.js" node "node --version"
require "npm" npm "npm --version"
require "curl" curl "curl --version"

if command -v dotnet >/dev/null 2>&1; then
  dotnet_version="$(dotnet --version 2>/dev/null || true)"
  if [[ -n "${dotnet_version}" ]]; then
    IFS=. read -r dotnet_major dotnet_minor _ <<< "${dotnet_version}"
    if [[ -z "${dotnet_major}" || -z "${dotnet_minor}" ]] \
      || [[ "${dotnet_major}" -lt 3 ]] \
      || { [[ "${dotnet_major}" -eq 3 ]] && [[ "${dotnet_minor}" -lt 1 ]]; }; then
      echo ""
      echo "WARN: .NET SDK ${dotnet_version} detected (this solution targets .NET Core 3.1 / SDK 3.1+)"
      echo "      Install a 3.1 or newer SDK: https://dotnet.microsoft.com/download"
      echo "      See README.md#prerequisites and docs/ci-and-builds.md"
    fi
  fi
fi

if command -v node >/dev/null 2>&1; then
  node_major="$(node -e "console.log(process.versions.node.split('.')[0])" 2>/dev/null || true)"
  if [[ -n "${node_major}" && "${node_major}" != "${RECOMMENDED_NODE_MAJOR}" ]]; then
    echo ""
    echo "WARN: Node.js major version is ${node_major} (recommended: ${RECOMMENDED_NODE_MAJOR} per .nvmrc and GitHub Actions CI)"
    echo "      Angular 11 front-end builds may fail on Node 17+ without NODE_OPTIONS=--openssl-legacy-provider"
    echo "      See README.md#troubleshooting or run: nvm use"
  fi
fi

echo ""
echo "==> Optional tools"
RECOMMENDED_DOTNET_EF_VERSION="5.0.17"
if dotnet tool list -g 2>/dev/null | grep -q 'dotnet-ef'; then
  dotnet_ef_version="$(dotnet tool list -g 2>/dev/null | awk '/^[[:space:]]*dotnet-ef[[:space:]]/{print $2; exit}')"
  echo "OK: dotnet-ef global tool (${dotnet_ef_version:-unknown version})"
  if [[ -n "${dotnet_ef_version}" && "${dotnet_ef_version%%.*}" != "5" ]]; then
    echo ""
    echo "WARN: dotnet-ef ${dotnet_ef_version} may not match EF Core 5.0.x in this solution"
    echo "      Run: make install-ef  (pins ${RECOMMENDED_DOTNET_EF_VERSION})"
    echo "      See docs/technology-stack.md and docs/faq.md#when-should-i-run-make-install-ef"
  fi
else
  echo "WARN: dotnet-ef not installed (run: make install-ef)"
fi

echo ""
if [[ "${fail}" -eq 1 ]]; then
  echo "Some required tools are missing. See README.md#prerequisites."
  exit 1
fi

echo "All required tools are available."
