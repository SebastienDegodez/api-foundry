#!/usr/bin/env bash
# Tests of test-part.sh, tested-run.sh, keep-coverage.sh and release-tag.sh, with stand-ins for dotnet, gh and git-cliff.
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
namespaces() {
  local part="$1" option="$2"
  arguments "$part" | grep -A1 -xe "$option" | grep '^Foundry' | sort
}

expect "the unit part runs the unit tests, unfiltered" "" "$(arguments unit | grep -e --filter || true)"
expect "the last part leaves out what the listed parts run, nothing else" \
  "$(namespaces containers --filter-namespace)" "$(namespaces others --filter-not-namespace)"
expect "the options go to dotnet test" "--coverage" "$(arguments unit --coverage | tail -1)"
for part in containers others; do
  expect "$part leaves the proofs of Kiota out" $'Category=KiotaClient\nCategory=KiotaHostileProof\nCategory=KiotaProof' \
    "$(arguments "$part" | grep '^Category' | sort)"
done
expect "every test project of the solution is in a part" \
  "$(cd "$scripts/../.." && grep -l '<IsTestProject>true' tests/*/*.csproj | xargs dirname | sort)" \
  "$( (arguments unit; arguments others) | grep '^tests/' | sort)"
expect "ci.yml runs every part" "unit containers others" \
  "$(sed -n 's/^ *part: \[\(.*\)\]$/\1/p' "$scripts/../workflows/ci.yml" | tr -d ,)"
languages_of() {
  sed -n "/^  $1:/,/^  [a-z-]*:\$/s/^ *language: \[\(.*\)\]\$/\1/p" "$scripts/../workflows/ci.yml" | tr -d , | tr ' ' '\n' | sort
}
languages_told() {
  grep -rhoP "Trait\(\"$1\", \"\K[a-z]+" "$scripts/../../tests/Foundry.IntegrationTest" --include='*.cs' | sort -u
}
expect "ci.yml proves Kiota in each language a proof is written for" "$(languages_told Proves)" "$(languages_of kiota-proof)"
expect "ci.yml compiles or loads the client of each other language" "$(languages_told Compiles)" "$(languages_of kiota-clients)"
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
artifact() {
  local expired="$1" head_repository="$2"
  echo "{\"artifacts\":[{\"expired\":$expired,\"workflow_run\":{\"id\":7,\"repository_id\":1,\"head_repository_id\":$head_repository}}]}" \
    > "$stubs/artifacts.json"
}
run() {
  local workflow="$1" event="$2" conclusion="$3"
  echo "{\"path\":\".github/workflows/$workflow\",\"event\":\"$event\",\"conclusion\":\"$conclusion\"}" > "$stubs/run-7.json"
}
tested() { bash "$scripts/tested-run.sh" ci-ok-abc ci.yml 2> /dev/null; }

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

# --- keep-coverage.sh: a later report stays
cat > "$stubs/memory.sh" <<'STUB'
case "$1" in
  load) mkdir -p "$2"; if [[ -n "${KEPT:-}" ]]; then echo "$KEPT" > "$2/sha.txt"; fi ;;
  save) echo "saved $4 at $(cat "$2/sha.txt"): $(ls "$2" | paste -sd ' ' -)" ;;
esac
STUB
printf '#!/usr/bin/env bash\necho "$POSITION"\n' > "$stubs/gh"
echo report > "$stubs/coverage.xml"
keep() {
  local kept="$1" position="$2"
  KEPT="$kept" POSITION="$position" GITHUB_SHA=new MEMORY_SCRIPT="$stubs/memory.sh" \
    bash "$scripts/keep-coverage.sh" "$stubs/coverage.xml" coverage-dotnet
}
saved="saved coverage-dotnet at new: coverage.xml.gz sha.txt"
expect "a first report is kept" "$saved" "$(keep "" "")"
expect "a report replaces an earlier one" "$saved" "$(keep old ahead)"
expect "a report never replaces a later one" "coverage-dotnet: main already has the report of a later commit (later)." "$(keep later behind)"

# --- release-tag.sh: a prerelease numbers the alphas of the next version
# git-cliff answers with the version in the file next; the tags are those of a repository of the test.
printf '#!/usr/bin/env bash\ncat "$(dirname "$0")/next"\n' > "$stubs/git-cliff"
chmod +x "$stubs/git-cliff"
releases="$stubs/releases"
git init --quiet "$releases"
commit() { git -C "$releases" -c user.name=test -c user.email=test@example.com commit --quiet --allow-empty --message "$1"; }
release_tag() { (cd "$releases" && bash "$scripts/release-tag.sh" "$1" 2> /dev/null) || echo "refused"; }
commit "feat: first"
echo v0.1.0 > "$stubs/next"
expect "the first prerelease is the alpha 1" "v0.1.0-alpha.1" "$(release_tag true)"
for alpha in 1 2 10; do git -C "$releases" tag "v0.1.0-alpha.$alpha"; done
expect "the next prerelease follows the highest alpha" "v0.1.0-alpha.11" "$(release_tag true)"
expect "the release drops the suffix" "v0.1.0" "$(release_tag false)"
git -C "$releases" tag v0.1.0
expect "nothing to release since the last release" "refused" "$(release_tag false)"
expect "no alpha of a version already released" "refused" "$(release_tag true)"
commit "feat: second"
echo v0.2.0 > "$stubs/next"
expect "the alphas of another version do not count" "v0.2.0-alpha.1" "$(release_tag true)"

# --- mutation-base.sh: the pull request follows the report of main
# main: 1 - 2 - 3; the pull request starts from 1 and was merged into 2.
repository="$stubs/repository"
inside() { git -C "$repository" -c user.name=t -c user.email=t@localhost "$@"; }
written() {
  local file="$1" text="$2"
  mkdir -p "$(dirname "$repository/$file")"
  echo "$text" > "$repository/$file"; inside add . ; inside commit --quiet -m "$text"; inside rev-parse HEAD
}
git init --quiet --initial-branch=main "$repository"
inside config commit.gpgsign false
first="$(written main.txt 1)"
second="$(written main.txt 2)"
third="$(written main.txt 3)"
inside checkout --quiet -b change "$first"
change="$(written change.txt change)"
merged_into() {
  local commit="$1"
  inside checkout --quiet --detach "$commit"; inside merge --quiet --no-ff --no-edit change
}
based() {
  local tested="$1"
  (cd "$repository" && bash "$scripts/mutation-base.sh" "$tested" > /dev/null 2>&1; echo "$? $(git rev-parse HEAD^1)")
}

merged_into "$second"
expect "a report of the base changes nothing" "0 $second" "$(based "$second")"
expect "an earlier report changes nothing" "0 $second" "$(based "$first")"
expect "no report changes nothing" "0 $second" "$(based "")"
expect "an unknown report changes nothing" "0 $second" "$(based 0123456789012345678901234567890123456789)"
expect "a later report becomes the base" "0 $third" "$(based "$third")"
expect "the change is still there" "$change" "$(inside rev-parse HEAD^2)"
inside checkout --quiet --detach "$third"
conflicting="$(written change.txt other)"
merged_into "$second"
expect "a conflict with main fails" "1" "$(based "$conflicting" | cut -d' ' -f1)"

# --- mutation-key.sh: only what decides the mutation result changes the key
inside reset --quiet --hard # the conflict above
infrastructure=src/Foundry.Infrastructure
inside checkout --quiet main
written src/Foundry.Domain/A.cs 1 > /dev/null
base="$(written tests/Foundry.UnitTest/T.cs 1)"
key() {
  local commit="$1"
  (cd "$repository" && bash "$scripts/mutation-key.sh" "$commit")
}
pushed() {
  local file="$1"
  inside checkout --quiet --detach "$base"; written src/Foundry.Domain/A.cs 2 > /dev/null; written "$file" pushed > /dev/null
}
same() { if [[ "$(key "$base")" == "$mutated" ]]; then echo same; else echo other; fi; }
pushed main.txt; mutated="$(key "$base")"
pushed webui/page.ts;                  expect "a push of a page keeps the key" "same" "$(same)"
pushed $infrastructure/Resources/i18n/m; expect "a push of a text keeps the key" "same" "$(same)"
pushed $infrastructure/S.cs;           expect "a push of an adapter changes the key" "other" "$(same)"
pushed src/Foundry.Domain/B.cs;        expect "a push of the domain changes the key" "other" "$(same)"
pushed tests/Foundry.UnitTest/T.cs;    expect "a push of a unit test changes the key" "other" "$(same)"
inside checkout --quiet main; base="$(written src/Foundry.Domain/C.cs 1)"
pushed main.txt;                       expect "a main that moved in the domain changes the key" "other" "$(same)"

exit "$((failures > 0))"
