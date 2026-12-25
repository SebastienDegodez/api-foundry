#!/usr/bin/env bash
# Walkthrough 2.2: the same gap filled without AI, then with the AI that Microcks simulates.
source "$(dirname "$0")/../../lib.sh"
contract="$SAMPLE/uploads/pastry-ai-gap.yaml"

# The price of the example, the origin of its value and the score, for the team of a user. The AI is asked again each time.
price() {
  call "$1" /api/proposals -X POST \
    -F "contract=@$contract" -F technique=nominal -F regenerateAi=true \
    | jq -r '.items[0] | .confidence.score as $score | .values[] | select(.path == "request.body.price") | "\(.value) \(.kind) \($score)"'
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
price=$(price karim)
[ "$price" = "0.50 generator 0.80" ] && ok "karim: 0.50, from a generator" || ko "karim: expected 0.50 from a generator, got '$price'"
pause

step
browse "#generate" "nadia / nadia-password"
price=$(price nadia)
[ "$price" = "12.50 ai 0.70" ] && ok "nadia: 12.50, from the AI, score 0.70" || ko "nadia: expected 12.50 from the AI with a score of 0.70, got '$price'"
pause

step
browse "#review"
pause
