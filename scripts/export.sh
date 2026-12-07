#!/usr/bin/env bash
# Exports the macOS and Windows release builds headlessly, then smoke-tests the macOS build.
#
# Usage: scripts/export.sh
#
# Outputs:
#   build/macos/HeroTD.app
#   build/windows/HeroTD.exe, HeroTD.console.exe, HeroTD.pck, data_*/ (.NET assemblies)
#
# Environment:
#   HEROTD_EXPORT_TIMEOUT  Watchdog per export in seconds (default 900).
#   GODOT                  Godot .NET editor binary (default godot-mono).
set -euo pipefail

# shellcheck source=lib/common.sh
source "$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/lib/common.sh"

readonly TEMPLATE_VERSION="4.7.2.stable.mono"
readonly TEMPLATE_DIR="${HOME}/Library/Application Support/Godot/export_templates/${TEMPLATE_VERSION}"
readonly EXPORT_TIMEOUT="${HEROTD_EXPORT_TIMEOUT:-900}"
readonly GODOT_BIN="${GODOT:-godot-mono}"
readonly GAME_DIR="${REPO_ROOT}/game"
readonly MACOS_DIR="${REPO_ROOT}/build/macos"
readonly WINDOWS_DIR="${REPO_ROOT}/build/windows"
readonly MACOS_APP="${MACOS_DIR}/HeroTD.app"
readonly WINDOWS_EXE="${WINDOWS_DIR}/HeroTD.exe"

[[ "${EXPORT_TIMEOUT}" =~ ^[1-9][0-9]*$ ]] \
  || die "HEROTD_EXPORT_TIMEOUT must be a positive integer (got '${EXPORT_TIMEOUT}')."
command -v "${GODOT_BIN}" >/dev/null 2>&1 || die "Godot binary not found on PATH: ${GODOT_BIN}"
[[ -f "${GAME_DIR}/export_presets.cfg" ]] || die "Missing ${GAME_DIR}/export_presets.cfg."

installed_version=""
if [[ -f "${TEMPLATE_DIR}/version.txt" ]]; then
  installed_version="$(head -n 1 "${TEMPLATE_DIR}/version.txt" | tr -d '[:space:]')"
fi
[[ "${installed_version}" == "${TEMPLATE_VERSION}" ]] \
  || die "Godot ${TEMPLATE_VERSION} export templates are not installed (expected ${TEMPLATE_DIR}/version.txt).
Run scripts/install-export-templates.sh first."
log "Export templates OK: ${TEMPLATE_DIR}"

# Start from empty output folders so stale files cannot satisfy the checks below.
rm -rf "${MACOS_DIR}" "${WINDOWS_DIR}"
mkdir -p "${MACOS_DIR}" "${WINDOWS_DIR}"

# export_preset <preset name> <absolute output path>
# Absolute paths are required: Godot resolves relative export paths against game/.
export_preset() {
  local preset="$1" output="$2" rc=0
  log "Exporting \"${preset}\" -> ${output} (watchdog ${EXPORT_TIMEOUT}s)"
  run_with_timeout "${EXPORT_TIMEOUT}" \
    "${GODOT_BIN}" --headless --path "${GAME_DIR}" --export-release "${preset}" "${output}" || rc=$?
  if [[ "${rc}" -eq "${TIMEOUT_EXIT_CODE}" ]]; then
    die "Export of \"${preset}\" timed out after ${EXPORT_TIMEOUT}s."
  elif [[ "${rc}" -ne 0 ]]; then
    die "Export of \"${preset}\" failed (exit code ${rc})."
  fi
}

export_preset "macOS" "${MACOS_APP}"
export_preset "Windows Desktop" "${WINDOWS_EXE}"

log "Verifying export outputs"
missing=()
for path in \
  "${MACOS_APP}/Contents/Info.plist" \
  "${WINDOWS_EXE}" \
  "${WINDOWS_DIR}/HeroTD.console.exe" \
  "${WINDOWS_DIR}/HeroTD.pck"; do
  [[ -f "${path}" ]] || missing+=("${path}")
done
compgen -G "${MACOS_APP}/Contents/Resources/*.pck" >/dev/null || missing+=("${MACOS_APP}/Contents/Resources/*.pck")
compgen -G "${WINDOWS_DIR}/data_*" >/dev/null || missing+=("${WINDOWS_DIR}/data_* (.NET assemblies)")
if [[ ${#missing[@]} -gt 0 ]]; then
  printf 'Missing: %s\n' "${missing[@]}" >&2
  die "Export finished but expected outputs are missing."
fi

if ! codesign --verify --deep --strict "${MACOS_APP}" 2>/dev/null; then
  warn "codesign --verify failed for ${MACOS_APP}; the smoke test below will show whether it launches."
fi

log "Smoke-testing the macOS export"
"${REPO_ROOT}/scripts/smoke-test.sh" macos-export

cat <<EOF

================================ Export summary ================================
macOS:   ${MACOS_APP}  (universal, ad-hoc signed; smoke test PASSED)
Windows: ${WINDOWS_DIR}/  (x86_64)
$(cd "${WINDOWS_DIR}" && ls -1 | sed 's/^/           /')

Manual Windows check (not run here):
  1. Copy the whole build/windows/ folder to a Windows x64 machine.
  2. In a terminal in that folder run:
       HeroTD.console.exe --headless -- --smoke-test
  3. Expect a 'SMOKE-TEST: result=PASS ...' line and exit code 0
     (PowerShell: \$LASTEXITCODE, cmd: %ERRORLEVEL%).
================================================================================
EOF
