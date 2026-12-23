#!/usr/bin/env bash
# Tests of test-part.sh and tested-run.sh, with stand-ins for dotnet and gh.
# Usage: bash .github/scripts/ci-scripts.test.sh
set -euo pipefail
scripts="$(cd "$(dirname "$0")" && pwd)"
stubs="$(mktemp -d)"
trap 'rm -rf "$stubs"' EXIT
export PATH="$stubs:$PATH"
failures=0

expect() {
  local name="$1" expected="$2" actual="$3"
  if [[ "$actual" == "$expected" ]]; then echo "ok: $name"; else
    echo "FAIL: $name"; diff <(echo "$expected") <(echo "$actual") || true; failures=$((failures + 1))
  fi
}

# --- test-part.sh: the parts of the integration tests complete each other
printf '#!/usr/bin/env bash\nprintf "%%s\\n" "$@"\n' > "$stubs/dotnet"
chmod +x "$stubs/dotnet"
arguments() { bash "$scripts/test-part.sh" "$@"; }
namespaces() { arguments "$1" | grep -A1 -xe "$2" | grep '^Foundry' | sort; }

expect "the unit part runs the unit tests, unfiltered" "" "$(arguments unit | grep -e --filter || true)"
expect "the last part leaves out what the listed parts run, nothing else" \
  "$(namespaces containers --filter-namespace)" "$(namespaces others --filter-not-namespace)"
expect "the options go to dotnet test" "--coverage" "$(arguments unit --coverage | tail -1)"
for part in containers others; do
  expect "$part leaves the proofs of Kiota out" $'Category=KiotaHostileProof\nCategory=KiotaProof' \
    "$(arguments "$part" | grep '^Category' | sort)"
done
expect "an unknown part fails" "2" "$(arguments nothing > /dev/null 2>&1 && echo 0 || echo $?)"

# --- tested-run.sh: only a green pull request run of ci.yml, of this repository, counts
# gh answers with the files artifacts.json and run-<id>.json, through the real jq filter of the script.
cat > "$stubs/gh" <<'STUB'
#!/usr/bin/env bash
case "$2" in
  *artifacts*) file=artifacts.json ;;
  *) file="run-${2##*/}.json" ;;
esac
[[ -f "$(dirname "$0")/$file" ]] || { echo "gh: HTTP 502" >&2; exit 1; }
jq -r "$4" "$(dirname "$0")/$file"
STUB
chmod +x "$stubs/gh"
artifact() { echo "{\"artifacts\":[{\"expired\":$1,\"workflow_run\":{\"id\":7,\"repository_id\":1,\"head_repository_id\":$2}}]}" > "$stubs/artifacts.json"; }
run() { echo "{\"path\":\".github/workflows/$1\",\"event\":\"$2\",\"conclusion\":\"$3\"}" > "$stubs/run-7.json"; }
tested() { bash "$scripts/tested-run.sh" abc 2> /dev/null; }

artifact false 1; run ci.yml pull_request success
expect "a green pull request run is found" "7" "$(tested)"
run ci.yml pull_request failure;      expect "a red run does not count" "" "$(tested)"
run other.yml pull_request success;   expect "another workflow does not count" "" "$(tested)"
run ci.yml push success;              expect "a push does not count" "" "$(tested)"
rm "$stubs/run-7.json";               expect "a run GitHub does not give does not count" "" "$(tested)"
run ci.yml pull_request success
artifact false 2;                     expect "a fork does not count" "" "$(tested)"
artifact true 1;                      expect "an expired artifact does not count" "" "$(tested)"
echo '{"artifacts":[]}' > "$stubs/artifacts.json"; expect "no artifact, no run" "" "$(tested)"
rm "$stubs/artifacts.json";           expect "GitHub not answering, no run" "" "$(tested)"

exit "$((failures > 0))"
