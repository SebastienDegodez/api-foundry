#!/usr/bin/env bash
# Plays a journey of walkthroughs/ step by step, and puts the sample back as new between two demos.
#   demo.sh 1|2|3 [en|fr]   plays the walkthroughs of a journey, in order (default: the language of the terminal)
#   demo.sh reset           forgets everything the sample kept and starts it again
set -euo pipefail
sample="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
compose() { docker compose -p foundry-sample -f "$sample/compose.yaml" "$@"; }

usage() {
  sed -n '2,4s/^# *//p' "$0"
  exit "$1"
}

reset() {
  # Every image first: nothing is left to fetch in front of the audience, and a failed build keeps the running sample.
  compose --profile demo --profile insurance pull --ignore-buildable --policy missing
  compose --profile demo --profile insurance --profile client build
  compose --profile "*" down -v
  rm -rf "$sample/out/src/Generated" "$sample/out/underwriting.arazzo.yaml"
  compose up -d --wait
  echo "The sample is as new: http://localhost:8084"
}

play() { # <journey> [en|fr]
  case "${2:-}" in
    "") ;;
    en | fr) export GUIDE_LANG=$2 ;;
    *) usage 1 ;;
  esac
  # No tool the scripts call exits with it, so an error never passes for a q.
  export QUIT_CODE=86
  local script status
  for script in "$sample/walkthroughs/$1"-*/*/play.sh; do
    status=0
    bash "$script" || status=$?
    [ "$status" -ne "$QUIT_CODE" ] || exit 0
    [ "$status" -eq 0 ] || exit "$status"
  done
}

case "${1:-}" in
  1 | 2 | 3) play "$@" ;;
  reset) reset ;;
  -h | --help) usage 0 ;;
  *) usage 1 ;;
esac
