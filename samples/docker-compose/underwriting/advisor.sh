#!/bin/sh
# The navigation of an underwriting advisor, as their page calls the underwriting service: for each company, open a
# case, poll it until the data review is expected, validate the data, poll it until the decision is expected, decide.
# Every call of one case carries the same x-correlation-id, as the page sends it: API Foundry groups the calls of a case
# into one session by this header. The same calls in the same order on each run (two rounds of five companies).
# Run by the advisor-navigation service; set UNDERWRITING_URL to play it against another address.
set -eu
underwriting="${UNDERWRITING_URL:-http://underwriting:8080}"
round_count="${ROUNDS:-2}"

i=0
until curl -s -o /dev/null "$underwriting/underwriting-cases/UW-0"; do
  i=$((i + 1)); [ "$i" -lt 60 ] || { echo "Underwriting did not answer at $underwriting" >&2; exit 1; }
  sleep 1
done

session=""
call() { # <method> <path> [json body]: prints the status, keeps the body in $body
  if [ $# -eq 3 ]; then
    body=$(curl -s -w '\n%{http_code}' -X "$1" "$underwriting$2" -H "x-correlation-id: $session" \
      -H 'Content-Type: application/json' -d "$3")
  else
    body=$(curl -s -w '\n%{http_code}' -X "$1" "$underwriting$2" -H "x-correlation-id: $session" -H 'Accept: application/json')
  fi
  status=$(printf '%s' "$body" | tail -n 1)
  body=$(printf '%s' "$body" | sed '$d')
  echo "  $status $1 $2"
}

wait_for() { # <case> <pending action>: reads the case until it waits for that action
  for _ in 1 2 3 4 5; do
    call GET "/underwriting-cases/$1"
    case "$body" in *"\"pendingAction\":\"$2\""*) return 0 ;; esac
  done
  echo "case $1 never waited for $2" >&2; exit 1
}

underwrite() { # <siren> <company> <decision json>
  session="advisor-$round-$1"
  echo "$2 ($1)"
  call POST /underwriting-cases "{\"siren\":\"$1\",\"product\":\"MULTIRISQUE_PRO\"}"
  case_id=$(printf '%s' "$body" | sed -n 's/.*"caseId":"\([^"]*\)".*/\1/p')
  if [ "$1" = 999999999 ]; then
    wait_for "$case_id" DECISION   # no customer: nothing to validate, the rule suggests NOT_ELIGIBLE at once
  else
    wait_for "$case_id" DATA_REVIEW
    call POST "/underwriting-cases/$case_id/data-review" '{"confirmed":true,"comment":"Données conformes"}'
    wait_for "$case_id" DECISION
  fi
  call POST "/underwriting-cases/$case_id/advisor-decision" "$3"
}

round=1
while [ "$round" -le "$round_count" ]; do
  echo "round $round"
  underwrite 100000002 "Atelier Mécanique Durand" '{"finalDecision":"ACCEPT"}'
  underwrite 100000001 "Boulangerie Les Délices du Port" '{"finalDecision":"ACCEPT_WITH_SURCHARGE"}'
  underwrite 100000003 "Transports Express Nord" '{"finalDecision":"REFUSE"}'
  # A reinforced decision: the first attempt forgets the reasons (400, not a step of the journey), the second acknowledges them.
  underwrite 100000004 "Restaurant Le Vieux Moulin" '{"finalDecision":"REVIEW","comment":"Visite sur place avant de conclure"}'
  call POST "/underwriting-cases/$case_id/advisor-decision" \
    '{"finalDecision":"REVIEW","comment":"Visite sur place avant de conclure","acknowledgedReasons":["FINANCIAL_FRAGILE","OPEN_LITIGATION","DATA_INCONSISTENT"]}'
  underwrite 999999999 "(unknown company)" \
    '{"finalDecision":"NOT_ELIGIBLE","comment":"Pas cliente","acknowledgedReasons":["UNKNOWN_CUSTOMER"]}'
  round=$((round + 1))
done
echo "navigation played"
