# The contract of the version in force may not be found in git: API Foundry tells why, this repository can do nothing.
fields=(outcome)
if ! jq -e '.outcome == "notImported"' "{{WorkFolder}}/regeneration.json" > /dev/null; then
  fields+=(api version repository commit)
fi
for field in "${fields[@]}"; do
  value=$(jq -er --arg field "$field" '.[$field]' "{{WorkFolder}}/regeneration.json" | tr -d '[:cntrl:]`')
  printf '%s=%s\n' "$field" "$value"
done >> "{{StepOutput}}"
# None when the team manages the version of the SDK itself.
for field in previousSdk sdk; do
  printf '%s=%s\n' "$field" "$(jq -r --arg field "$field" '.[$field] // empty' "{{WorkFolder}}/regeneration.json" | tr -cd '0-9A-Za-z.-')"
done >> "{{StepOutput}}"
