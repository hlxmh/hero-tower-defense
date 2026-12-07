#!/usr/bin/env bash
# Checks that game/HeroTD.Game.csproj repeats Directory.Build.props's <TargetFramework> literally.
# The Godot editor rewrites a missing or property-based TFM in the game csproj, so the two must
# be kept in sync by hand; this script (run in CI) catches drift.
set -euo pipefail

# shellcheck source=lib/common.sh
source "$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/lib/common.sh"

PROPS_FILE="${REPO_ROOT}/Directory.Build.props"
GAME_CSPROJ="${REPO_ROOT}/game/HeroTD.Game.csproj"

# Prints the single <TargetFramework> value in a file; fails if there is none or more than one.
extract_tfm() {
  local file="$1" values count
  [[ -f "$file" ]] || die "File not found: ${file}"
  values="$(sed -n 's:.*<TargetFramework>\([^<]*\)</TargetFramework>.*:\1:p' "$file" | tr -d '[:blank:]\r')"
  count="$(printf '%s' "$values" | grep -c . || true)"
  if [[ "$count" -eq 0 ]]; then
    die "No <TargetFramework> found in ${file}"
  elif [[ "$count" -gt 1 ]]; then
    die "Expected exactly one <TargetFramework> in ${file}, found ${count}: $(printf '%s' "$values" | tr '\n' ' ')"
  fi
  printf '%s' "$values"
}

props_tfm="$(extract_tfm "$PROPS_FILE")"
game_tfm="$(extract_tfm "$GAME_CSPROJ")"

if [[ "$game_tfm" == *"\$("* ]]; then
  die "${GAME_CSPROJ} must use a literal <TargetFramework> (found '${game_tfm}'); the Godot editor rewrites property-based values."
fi

if [[ "$props_tfm" != "$game_tfm" ]]; then
  die "TargetFramework mismatch: Directory.Build.props has '${props_tfm}' but game/HeroTD.Game.csproj has '${game_tfm}'. Update the csproj to match."
fi

printf 'TargetFramework OK: %s\n' "$props_tfm"
