#!/usr/bin/env bash
# Runs the game's headless smoke test and checks its SMOKE-TEST report line.
#
# Usage: scripts/smoke-test.sh <mode>
#   editor        Run the project through the Godot editor binary (godot-mono).
#                 Requires the reported .NET major version >= 10.
#   macos-export  Run the exported app at build/macos/HeroTD.app.
#                 Requires the reported .NET major version == 10.
#
# Environment:
#   HEROTD_SMOKE_TIMEOUT  Watchdog in seconds (default 60). A C# assembly that fails to
#                         load makes Godot hang instead of exiting; the watchdog catches it.
#   GODOT                 Godot .NET editor binary for "editor" mode (default godot-mono).
set -euo pipefail

# shellcheck source=lib/common.sh
source "$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/lib/common.sh"

readonly MARKER='SMOKE-TEST: '
readonly SMOKE_TIMEOUT="${HEROTD_SMOKE_TIMEOUT:-60}"
readonly GODOT_BIN="${GODOT:-godot-mono}"
readonly MACOS_APP="${REPO_ROOT}/build/macos/HeroTD.app"
# Where Godot.NET.Sdk puts the Debug build that editor-mode runs load.
readonly EDITOR_GAME_DLL="${REPO_ROOT}/game/.godot/mono/temp/bin/Debug/HeroTD.Game.dll"

usage() {
  printf 'Usage: %s <editor|macos-export>\n' "$(basename "$0")" >&2
  exit 2
}

[[ $# -eq 1 ]] || usage
mode="$1"

[[ "${SMOKE_TIMEOUT}" =~ ^[1-9][0-9]*$ ]] \
  || die "HEROTD_SMOKE_TIMEOUT must be a positive integer (got '${SMOKE_TIMEOUT}')."

# Reads CFBundleExecutable from an app bundle's Info.plist.
bundle_executable() {
  local plist="$1/Contents/Info.plist"
  [[ -f "${plist}" ]] || die "Info.plist not found: ${plist} (run scripts/export.sh first)."
  local name
  name="$(plutil -extract CFBundleExecutable raw -o - "${plist}" 2>/dev/null)" \
    || name="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleExecutable' "${plist}" 2>/dev/null)" \
    || die "Could not read CFBundleExecutable from ${plist}."
  [[ -n "${name}" ]] || die "CFBundleExecutable is empty in ${plist}."
  printf '%s\n' "${name}"
}

case "${mode}" in
  editor)
    command -v "${GODOT_BIN}" >/dev/null 2>&1 || die "Godot binary not found on PATH: ${GODOT_BIN}"
    # Headless Godot doesn't compile C#; without a build it hangs until the watchdog fires.
    [[ -f "${EDITOR_GAME_DLL}" ]] || die "No game build at ${EDITOR_GAME_DLL}; run 'dotnet build HeroTD.sln' first."
    cmd=("${GODOT_BIN}" --headless --path "${REPO_ROOT}/game" -- --smoke-test)
    dotnet_rule="ge10"
    ;;
  macos-export)
    exe="${MACOS_APP}/Contents/MacOS/$(bundle_executable "${MACOS_APP}")"
    [[ -f "${exe}" && -x "${exe}" ]] || die "Exported executable not found or not executable: ${exe}"
    cmd=("${exe}" --headless -- --smoke-test)
    dotnet_rule="eq10"
    ;;
  *)
    usage
    ;;
esac

output_file="$(mktemp "${TMPDIR:-/tmp}/herotd-smoke.XXXXXX")"
trap 'rm -f "${output_file}"' EXIT

log "Smoke test (${mode}), watchdog ${SMOKE_TIMEOUT}s: ${cmd[*]}"
rc=0
run_with_timeout "${SMOKE_TIMEOUT}" "${cmd[@]}" >"${output_file}" 2>&1 || rc=$?

failures=()

if [[ "${rc}" -eq "${TIMEOUT_EXIT_CODE}" ]]; then
  failures+=("timed out after ${SMOKE_TIMEOUT}s (process killed; a C# assembly load failure hangs Godot)")
elif [[ "${rc}" -ne 0 ]]; then
  failures+=("process exited with code ${rc}")
fi

smoke_lines="$(tr -d '\r' <"${output_file}" | grep -E "^${MARKER}" || true)"
line_count=0
[[ -n "${smoke_lines}" ]] && line_count="$(printf '%s\n' "${smoke_lines}" | wc -l | tr -d ' ')"
smoke_line="$(printf '%s\n' "${smoke_lines}" | head -n 1)"

if [[ "${line_count}" -eq 0 ]]; then
  failures+=("no '${MARKER}' line in output")
else
  [[ "${line_count}" -eq 1 ]] || failures+=("expected exactly one '${MARKER}' line, got ${line_count}")

  # Fields are " | "-separated key=value pairs after the marker.
  field() { printf '%s\n' "${smoke_line#"${MARKER}"}" | tr '|' '\n' | sed -n "s/^ *$1=\(.*[^ ]\) *\$/\1/p" | head -n 1; }
  result="$(field result)"
  dotnet_version="$(field dotnet)"

  [[ "${result}" == "PASS" ]] || failures+=("result is '${result:-<missing>}', expected PASS")

  dotnet_major="${dotnet_version%%.*}"
  if [[ ! "${dotnet_major}" =~ ^[0-9]+$ ]]; then
    failures+=("could not parse dotnet version '${dotnet_version:-<missing>}'")
  elif [[ "${dotnet_rule}" == "ge10" && "${dotnet_major}" -lt 10 ]]; then
    failures+=("dotnet ${dotnet_version}: major version must be >= 10")
  elif [[ "${dotnet_rule}" == "eq10" && "${dotnet_major}" -ne 10 ]]; then
    failures+=("dotnet ${dotnet_version}: major version must be exactly 10 (exported runtime)")
  fi
fi

if [[ ${#failures[@]} -eq 0 ]]; then
  printf '%s\n' "${smoke_line}"
  printf 'SMOKE TEST PASSED (%s)\n' "${mode}"
  exit 0
fi

printf -- '--- process output (exit code %s) ---\n' "${rc}" >&2
cat "${output_file}" >&2
printf -- '--- end of output ---\n' >&2
[[ -n "${smoke_line}" ]] && printf '%s\n' "${smoke_line}"
printf 'SMOKE TEST FAILED (%s):\n' "${mode}" >&2
printf '  - %s\n' "${failures[@]}" >&2
exit 1
