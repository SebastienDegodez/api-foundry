#!/usr/bin/env bash
# Walkthrough 3.1: the page of an API in the portal, its reviewed examples, a try on the mock, the context for an agent.
source "$(dirname "$0")/../../lib.sh"
page="/api/portal/apis/Underwriting%20cases"

title

step
need_stack
pause

step
browse "#catalogue" "karim / karim-password"
context=$(call karim "$page/context.md")
grep -q "5 examples reviewed and delivered" <<<"$context" && ok "Underwriting cases: 5 examples reviewed and delivered" \
  || ko "no delivered example on Underwriting cases: demo.sh reset brings the sample data back"
pause

step
call karim "$page/operations/createUnderwritingCase" | jq -e 'tostring | contains("atelier-durand")' >/dev/null \
  && ok "POST /underwriting-cases shows its reviewed example" || ko "POST /underwriting-cases shows no reviewed example"
pause

step
answer=$(call karim "$page/operations/createUnderwritingCase/examples/atelier-durand/try" -X POST)
printf '%s\n' "$answer" | jq -r '"   \(.status)  \(.body)"'
printf '%s' "$answer" | jq -e '.status == 202 and (.body | contains("UW-1002"))' >/dev/null && ok "the mock answers the reviewed example" \
  || ko "the mock does not answer the reviewed example"
pause

step
call karim "$page/operations/createUnderwritingCase/context.md" | sed -n 1,12p | sed 's/^/   /'
index=$(call karim /llms.txt)
grep -q "Underwriting cases" <<<"$index" && ok "llms.txt lists Underwriting cases" || ko "llms.txt does not list Underwriting cases"
pause
