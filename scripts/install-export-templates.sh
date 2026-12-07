#!/usr/bin/env bash
# Installs the official Godot .NET (mono) export templates on macOS.
#
# Usage:
#   scripts/install-export-templates.sh [path/to/Godot_v<ver>-stable_mono_export_templates.tpz]
#
# With a path, installs from that already-downloaded archive (e.g. fetched in a browser).
# Without one, downloads the archive (~1.2 GB) with curl. Either way the archive is verified
# against the release's SHA512-SUMS.txt before anything is installed.
set -euo pipefail

# shellcheck source=lib/common.sh
source "$(dirname "${BASH_SOURCE[0]}")/lib/common.sh"

GODOT_VERSION="4.7.2"
TEMPLATE_VERSION="${GODOT_VERSION}.stable.mono"
RELEASE_BASE_URL="https://github.com/godotengine/godot/releases/download/${GODOT_VERSION}-stable/"
TPZ_FILE="Godot_v${GODOT_VERSION}-stable_mono_export_templates.tpz"
SUMS_FILE="SHA512-SUMS.txt"
DEST_DIR="${HOME}/Library/Application Support/Godot/export_templates/${TEMPLATE_VERSION}"
# Staging folder next to DEST_DIR; renamed into place only after a complete copy, so an
# interrupted install never leaves a DEST_DIR that looks installed.
STAGING_DIR="${DEST_DIR}.partial"

# Prints the first line of a file with surrounding whitespace/CR removed.
read_version() { head -n 1 "$1" | tr -d '[:space:]'; }

[[ $# -le 1 ]] || die "Usage: $0 [path/to/${TPZ_FILE}]"
LOCAL_TPZ="${1:-}"

if [[ "$(uname -s)" != "Darwin" ]]; then
  die "This script supports macOS only (detected: $(uname -s))."
fi

for cmd in curl shasum unzip awk; do
  command -v "$cmd" >/dev/null 2>&1 || die "Required command not found: $cmd"
done

if [[ -f "${DEST_DIR}/version.txt" ]] && [[ "$(read_version "${DEST_DIR}/version.txt")" == "${TEMPLATE_VERSION}" ]]; then
  log "Godot ${TEMPLATE_VERSION} export templates are already installed at: ${DEST_DIR}"
  exit 0
fi

if [[ -n "${LOCAL_TPZ}" ]]; then
  [[ -f "${LOCAL_TPZ}" ]] || die "File not found: ${LOCAL_TPZ}"
  [[ "$(basename "${LOCAL_TPZ}")" == "${TPZ_FILE}" ]] \
    || warn "File name is not ${TPZ_FILE}; relying on the checksum to confirm it is the right archive."
fi

WORK_DIR="$(mktemp -d "${TMPDIR:-/tmp}/herotd-templates.XXXXXX")"
trap 'rm -rf "${WORK_DIR}" "${STAGING_DIR}"' EXIT
log "Using temporary directory: ${WORK_DIR}"

log "Downloading ${SUMS_FILE}..."
curl -fL --retry 3 -o "${WORK_DIR}/${SUMS_FILE}" "${RELEASE_BASE_URL}${SUMS_FILE}"

if [[ -n "${LOCAL_TPZ}" ]]; then
  TPZ_PATH="${LOCAL_TPZ}"
  log "Using local archive: ${TPZ_PATH}"
else
  TPZ_PATH="${WORK_DIR}/${TPZ_FILE}"
  log "Downloading ${TPZ_FILE} (~1.2 GB, this may take a while)..."
  log "If the download keeps failing, fetch ${RELEASE_BASE_URL}${TPZ_FILE} in a browser and pass the file path to this script."
  curl -fL --retry 3 -o "${TPZ_PATH}" "${RELEASE_BASE_URL}${TPZ_FILE}"
fi

log "Verifying SHA-512 checksum..."
expected_sum="$(awk -v f="${TPZ_FILE}" '{ name = $2; sub(/^\*/, "", name); if (name == f) { print $1; exit } }' "${WORK_DIR}/${SUMS_FILE}")"
[[ -n "${expected_sum}" ]] || die "No checksum line for ${TPZ_FILE} in ${SUMS_FILE}."
actual_sum="$(shasum -a 512 "${TPZ_PATH}" | awk '{ print $1 }')"
if [[ "${actual_sum}" != "${expected_sum}" ]]; then
  die "Checksum mismatch for ${TPZ_PATH} (incomplete or wrong download?).
  expected: ${expected_sum}
  actual:   ${actual_sum}"
fi
log "Checksum OK."

log "Extracting templates..."
EXTRACT_DIR="${WORK_DIR}/extract"
mkdir "${EXTRACT_DIR}"
unzip -q "${TPZ_PATH}" -d "${EXTRACT_DIR}"

SRC_DIR="${EXTRACT_DIR}/templates"
[[ -d "${SRC_DIR}" ]] || die "Archive does not contain a top-level templates/ folder."
[[ -f "${SRC_DIR}/version.txt" ]] || die "Archive is missing templates/version.txt."
archive_version="$(read_version "${SRC_DIR}/version.txt")"
[[ "${archive_version}" == "${TEMPLATE_VERSION}" ]] \
  || die "Unexpected template version in archive: '${archive_version}' (expected '${TEMPLATE_VERSION}')."

log "Installing to: ${DEST_DIR}"
mkdir -p "$(dirname "${DEST_DIR}")"
rm -rf "${STAGING_DIR}"
cp -R "${SRC_DIR}" "${STAGING_DIR}"
# DEST_DIR may hold a different or broken install (the version check above failed).
rm -rf "${DEST_DIR}"
mv "${STAGING_DIR}" "${DEST_DIR}"

installed_version="$(read_version "${DEST_DIR}/version.txt")"
[[ "${installed_version}" == "${TEMPLATE_VERSION}" ]] \
  || die "Installed version.txt reads '${installed_version}' (expected '${TEMPLATE_VERSION}')."

log "Success: Godot ${TEMPLATE_VERSION} export templates installed at ${DEST_DIR}"
