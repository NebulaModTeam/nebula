#!/usr/bin/env bash
# Stop scenario test instance NAME under Wine: wait DSP_STOP_GRACE seconds for it to quit, then kill it. Returns once its
# process is gone. Settings: see common.sh.
set -euo pipefail
name="${1:?usage: $0 NAME}"
# shellcheck source=common.sh
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"

# $1 = seconds
gone_within() {
  local i
  for ((i = 0; i < $1; i++)); do
    running || return 0
    sleep 1
  done
  ! running
}
gone_within "$DSP_STOP_GRACE" && exit 0
pkill -f "$process" || true
gone_within 10 || fail "$name does not exit"
