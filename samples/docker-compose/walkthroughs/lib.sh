#!/usr/bin/env bash
# Shared by the play.sh of each walkthrough: each step prints its section of the guide, runs the commands it shows, opens
# the screen to look at, checks through the API what that screen should show, then waits for Enter.
#   GUIDE_LANG=fr  prints README.fr.md, en prints README.md (default: the language of the terminal)
#   AUTO=1         plays every step without waiting and opens no browser (what CI or a rehearsal runs)
#   OPEN=0         opens no browser, prints the address instead
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"
HERE="$(cd "$(dirname "$0")" && pwd)"
case "${GUIDE_LANG:-${LC_ALL:-${LANG:-en}}}" in fr*) GUIDE_LANG=fr; GUIDE="$HERE/README.fr.md" ;; *) GUIDE_LANG=en; GUIDE="$HERE/README.md" ;; esac
SAMPLE="$ROOT/samples/docker-compose"
WEB="${FOUNDRY_WEB:-http://localhost:8084}"
API="${FOUNDRY_API:-http://localhost:8088}"
KEYCLOAK="${KEYCLOAK:-http://localhost:8180}"
compose() { docker compose -p foundry-sample -f "$SAMPLE/compose.yaml" "$@"; }
# The demo services publish a port each: the one a service already holds, so that a walkthrough leaves the ports of the
# others free, else the first free port from its default.
free_port() { local port=$1; while (echo >"/dev/tcp/127.0.0.1/$port") 2>/dev/null; do port=$((port + 1)); done; echo "$port"; }
demo_port() { # <service> <default port>
  local published
  published="$(compose --profile demo --profile insurance port "$1" 8080 2>/dev/null)" || published=""
  if [[ "${published##*:}" =~ ^[1-9][0-9]*$ ]]; then echo "${published##*:}"; else free_port "$2"; fi
}
export GREENHOUSE_PORT="${GREENHOUSE_PORT:-$(demo_port greenhouse 8090)}"
export UNDERWRITING_PORT="${UNDERWRITING_PORT:-$(demo_port underwriting 8091)}"

if [ -t 1 ]; then bold=$'\033[1m'; dim=$'\033[2m'; green=$'\033[32m'; red=$'\033[31m'; off=$'\033[0m'; else bold=; dim=; green=; red=; off=; fi
step_number=0

# Markdown read in a terminal: bold for the names of the page, links and code without their marks.
plain() { sed -E -e 's/\[([^]]+)\]\([^)]+\)/\1/g' -e "s/\*\*([^*]+)\*\*/$bold\1$off/g" -e 's/`//g' -e 's/^/   /'; }

# The title of the guide and what it says before its first command.
title() {
  printf '\n%s%s%s\n' "$bold" "$(sed -n '1s/^# //p' "$GUIDE")" "$off"
  awk 'NR > 2 { if (/^```|^## /) exit; print }' "$GUIDE" | sed -e '$!b' -e '/^$/d' | plain
}

# The next numbered section of the guide.
step() {
  step_number=$((step_number + 1))
  local section
  section="$(awk -v heading="## $step_number." 'index($0, "## ") == 1 { on = (index($0, heading " ") == 1) } on' "$GUIDE")"
  [ -n "$section" ] || ko "$GUIDE has no section $step_number"
  printf '\n%s%s%s\n' "$bold" "$(printf '%s\n' "$section" | sed -n '1s/^## //p')" "$off"
  printf '%s\n' "$section" | sed -e 1,2d -e '$!b' -e '/^$/d' | plain
}

run() {
  # A token is shown by its name, never printed.
  printf '   %s$ %s%s\n' "$dim" "$(printf '%s' "$*" | sed -E -e 's/Bearer [A-Za-z0-9._-]+/Bearer $TOKEN/g' -e "s|$ROOT/||g")" "$off" >&2
  "$@"
}

browse() { # <path of the page> <what to do there>
  printf '   %s→ %s%s%s\n' "$bold" "$WEB/$1" "$off" "${2:+  ($2)}"
  [ "${AUTO:-0}" != 1 ] && [ "${OPEN:-1}" = 1 ] || return 0
  local opener
  for opener in open xdg-open; do
    if command -v "$opener" >/dev/null; then "$opener" "$WEB/$1" >/dev/null 2>&1 || true; return 0; fi
  done
}

ok() { printf '   %s✓ %s%s\n' "$green" "$1" "$off"; }
ko() { printf '   %s✗ %s%s\n' "$red" "$1" "$off"; exit 1; }

pause() {
  [ "${AUTO:-0}" = 1 ] && return 0
  local answer prompt="Enter for the next step, q to stop"
  [ "$GUIDE_LANG" != fr ] || prompt="Entrée pour l'étape suivante, q pour arrêter"
  read -r -p "   ↵ $prompt " answer </dev/tty
  # demo.sh gives a code of its own to q, to stop the journey too.
  [ "$answer" != q ] || exit "${QUIT_CODE:-0}"
}

# A token of a demo user, from the direct grant of the client foundry-smoke (never the web page's client).
token() {
  curl -fsS --max-time 30 "$KEYCLOAK/realms/foundry/protocol/openid-connect/token" \
    -d grant_type=password -d client_id=foundry-smoke -d "username=$1" -d "password=$1-password" | jq -er .access_token
}

# A call to the API as a demo user, with a token of its own: a person may stay on a step longer than a token lives.
call() { # <user> <path> [curl options]
  local user=$1 path=$2
  shift 2
  curl -fsS -H "Authorization: Bearer $(token "$user")" "$@" "$API$path"
}

# Without the demo profiles: each case starts the service it shows, and a one-shot traffic container that exits makes
# "up --wait" fail.
need_stack() {
  command -v jq >/dev/null || ko "jq is needed to check what the screens show"
  if ! curl -fs -o /dev/null --max-time 5 "$WEB/q/health/ready"; then
    printf '   %s\n' "The stack is not up. Starting it (first build: a few minutes)."
    run compose up -d --build --wait
  fi
  ok "API Foundry answers at $WEB"
}

# The traffic Foundry keeps lives in memory: restarting its API starts a walkthrough on a clean slate (decisions stay).
fresh_traffic() {
  run compose restart foundry-api >/dev/null
  until curl -fs -o /dev/null --max-time 5 "$WEB/q/health/ready"; do sleep 2; done
  ok "Foundry restarted: no traffic kept yet"
}
