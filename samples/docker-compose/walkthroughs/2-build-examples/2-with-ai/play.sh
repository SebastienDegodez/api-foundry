#!/usr/bin/env bash
# Walkthrough 2.2: the same gap filled without AI, then with the AI that Microcks simulates.
source "$(dirname "$0")/../../lib.sh"
contract="$SAMPLE/uploads/pastry-ai-gap.yaml"

# The price of the first example and the origin of its value, for the team of a user. The AI is asked again each time.
price() {
  call "$1" /api/proposals -X POST \
    -F "contract=@$contract" -F technique=nominal -F regenerateAi=true \
    | jq -r '.items[0].values[] | select(.kind == "ai" or .kind == "generator") | .kind'
}

title

step
need_stack
pause

step
run grep -nA 12 'properties:' "$contract"
pause

step
browse "#generate" "karim / karim-password"
origin=$(price karim)
[ "$origin" = generator ] && ok "karim: the price comes from a generator" || ko "karim: the price comes from '$origin', not from a generator"
pause

step
browse "#generate" "nadia / nadia-password"
origin=$(price nadia)
[ "$origin" = ai ] && ok "nadia: the price comes from the AI" || ko "nadia: the price comes from '$origin', not from the AI"
pause

step
browse "#review"
pause
