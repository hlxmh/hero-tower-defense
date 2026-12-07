#!/usr/bin/env bash
# Shared helpers for the scripts in scripts/. Source this file; do not execute it.
#
# After sourcing, REPO_ROOT holds the absolute path of the repository root.

# Exit code returned by run_with_timeout when the watchdog fires (same as GNU timeout).
# shellcheck disable=SC2034  # used by the scripts that source this file
readonly TIMEOUT_EXIT_CODE=124

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
# shellcheck disable=SC2034
readonly REPO_ROOT

log() { printf '==> %s\n' "$*"; }
warn() { printf 'WARNING: %s\n' "$*" >&2; }
die() { printf 'ERROR: %s\n' "$*" >&2; exit 1; }

# terminate_process <pid>
#
# Sends SIGTERM to the process and its direct children, then SIGKILL if it is still alive
# after a 5 s grace period. Always returns 0, so it is safe under `set -e` and in traps.
terminate_process() {
  local pid="$1"
  pkill -TERM -P "${pid}" 2>/dev/null || true
  kill -TERM "${pid}" 2>/dev/null || true
  for _ in 1 2 3 4 5 6 7 8 9 10; do
    kill -0 "${pid}" 2>/dev/null || return 0
    sleep 0.5
  done
  pkill -KILL -P "${pid}" 2>/dev/null || true
  kill -KILL "${pid}" 2>/dev/null || true
}

# run_with_timeout <seconds> <cmd> [args...]
#
# Runs the command with a watchdog (macOS ships no `timeout`). Returns the command's exit
# code, or TIMEOUT_EXIT_CODE (124) if it was still running after <seconds> and had to be
# killed (see terminate_process). Safe to call under `set -e` when used as
# `run_with_timeout ... || rc=$?`.
#
# SIGINT/SIGTERM to the calling script stop the command and the watchdog, then exit the
# script with 130/143. Non-interactive bash starts background jobs with SIGINT ignored, so
# without this Ctrl-C would leave the command running until the watchdog fired.
run_with_timeout() {
  local seconds="$1"
  shift
  [[ "${seconds}" =~ ^[1-9][0-9]*$ ]] || die "run_with_timeout: invalid seconds '${seconds}'"
  [[ $# -gt 0 ]] || die "run_with_timeout: no command given"

  local flag_file
  flag_file="$(mktemp "${TMPDIR:-/tmp}/herotd-timeout.XXXXXX")" || die "run_with_timeout: mktemp failed"

  "$@" &
  local cmd_pid=$!

  # The watchdog's output goes to /dev/null so it never holds a caller's pipe or $(...) open.
  (
    trap 'kill "${sleep_pid}" 2>/dev/null; exit 0' TERM
    sleep "${seconds}" &
    sleep_pid=$!
    wait "${sleep_pid}"
    if kill -0 "${cmd_pid}" 2>/dev/null; then
      echo timeout >"${flag_file}"
      terminate_process "${cmd_pid}"
    fi
  ) >/dev/null 2>&1 &
  local watchdog_pid=$!

  local saved_traps
  saved_traps="$(trap -p INT TERM)"
  # The handler runs inside this function, so it sees the locals above.
  trap '_run_with_timeout_abort 130' INT
  trap '_run_with_timeout_abort 143' TERM

  local rc=0
  wait "${cmd_pid}" || rc=$?

  trap - INT TERM
  eval "${saved_traps}"

  kill -TERM "${watchdog_pid}" 2>/dev/null || true
  wait "${watchdog_pid}" 2>/dev/null || true

  if [[ -s "${flag_file}" ]]; then
    rc="${TIMEOUT_EXIT_CODE}"
  fi
  rm -f "${flag_file}"
  return "${rc}"
}

# Signal handler for run_with_timeout; relies on its cmd_pid, watchdog_pid and flag_file.
_run_with_timeout_abort() {
  local exit_code="$1"
  trap - INT TERM
  kill -TERM "${watchdog_pid}" 2>/dev/null || true
  terminate_process "${cmd_pid}"
  wait "${cmd_pid}" "${watchdog_pid}" 2>/dev/null || true
  rm -f "${flag_file}"
  exit "${exit_code}"
}
