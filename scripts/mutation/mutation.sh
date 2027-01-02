#!/usr/bin/env bash
# Mutation testing of Foundry.Domain and Foundry.Application against Foundry.UnitTest with Stryker.NET (Microsoft
# Testing Platform runner), with one combined score and the share of mutants killed by a Gherkin scenario.
#
#   scripts/mutation/mutation.sh plan <output>   the parts of the complete run, one bounded context each (parts.py): writes
#                                                <output>/plan.json and <output>/jobs.json. MAIN is the folder of the report of main
#                                                and of the plan of its last complete run.
#   scripts/mutation/mutation.sh part <id> <plan> [output]  one part: the use cases and the model of a context, one project
#                                                after the other, in one report. The jobs of the complete run in CI,
#                                                whose reports are then combined.
#   scripts/mutation/mutation.sh since <target> [output]  only the mutants of the files changed since <target> (a pull
#                                                request). Stryker 5.2.0 --since misreads every file as a test file in
#                                                solution mode, so this mode runs project by project (config in
#                                                tests/Foundry.UnitTest) and combines the reports. With MAIN_REPORT (the
#                                                complete report of main) and CHANGED (the paths changed since <target>, one
#                                                per line), Stryker gets only the tests this change needs
#                                                and the mutants they may decide (useful_tests.py); without them it captures the coverage of every test.
#   scripts/mutation/mutation.sh api <project> [output]   the weekly API run, from tests/Foundry.IntegrationTest (Docker needed
#                                                for the few API tests that use Microcks): one project (Stryker captures
#                                                the coverage of every test once per project it mutates) against the API
#                                                tests (stryker-config.api.json): Foundry.Api, or Foundry.Domain and
#                                                Foundry.Application for the survivors of the unit run (rescue.py). CI runs
#                                                it, gate in mutation-api.yml. MUTATE, one glob per line, replaces the files
#                                                it mutates (a shard, or the survivors). LABEL names them. SINCE, a
#                                                commit, keeps only the mutants changed since, maybe none.
#
# THRESHOLD (default 90) is the combined score under which the script fails; a run that mapped no test always fails.
set -euo pipefail

mode="${1:?usage: scripts/mutation/mutation.sh plan <output>|part <id> <plan>|since <target>|api <project> [output]}"
root="$(cd "$(dirname "$0")/../.." && pwd)"
threshold="${THRESHOLD:-90}"
summary="$root/scripts/mutation/summary.py"
# Stryker.NET is pinned in .config/dotnet-tools.json: a global install of another version maps no test to its
# mutants under the MTP runner and reports a wrong, very low score.
(cd "$root" && dotnet tool restore >/dev/null)
echo "Stryker.NET $(cd "$root" && dotnet tool list --local | awk '$1 == "dotnet-stryker" {print $2}') (pinned)"

# list_tests <file>: the tests of Foundry.UnitTest, as JSON, from its folder.
list_tests() {
  local file="$1"
  dotnet build --configuration Release --verbosity quiet
  ./bin/Release/net10.0/Foundry.UnitTest -list full/json -preEnumerateTheories > "$file"
}

case "$mode" in
  plan)
    out="${2:?usage: scripts/mutation/mutation.sh plan <output>}"
    mkdir -p "$out" && out="$(cd "$out" && pwd)"
    main="$(realpath -m "${MAIN:-$out/none}")"
    cd "$root/tests/Foundry.UnitTest"
    list_tests "$out/tests.json"
    python3 "$root/scripts/mutation/parts.py" plan --main "$main/mutation-report.json" --last "$main/plan.json" \
      --tests "$out/tests.json" --output "$out/plan.json" > "$out/jobs.json"
    ;;
  part)
    part="${2:?usage: scripts/mutation/mutation.sh part <id> <plan> [output]}"
    plan="$(realpath "${3:?usage: scripts/mutation/mutation.sh part <id> <plan> [output]}")"
    out="${4:-$root/StrykerOutput/part}"
    rm -rf "$out" && mkdir -p "$out" && out="$(cd "$out" && pwd)"
    cd "$root/tests/Foundry.UnitTest"
    dotnet build --configuration Release --verbosity quiet
    reports=()
    for project in Foundry.Domain Foundry.Application; do
      code=0
      python3 "$root/scripts/mutation/parts.py" config --plan "$plan" --part "$part" --project "$project" \
        --config stryker-config.json --output "$out/$project.json" || code=$?
      if [[ "$code" == 4 ]]; then continue; fi
      if [[ "$code" != 0 ]]; then exit "$code"; fi
      dotnet tool run dotnet-stryker --skip-version-check --config-file "$out/$project.json" --project "$project.csproj" --output "$out/$project"
      reports+=("$out/$project/reports/mutation-report.json")
    done
    python3 "$root/scripts/mutation/parts.py" combine --output "$out/mutation-report.json" "${reports[@]}"
    python3 "$summary" --threshold "$threshold" --label "$part" "$out/mutation-report.json"
    ;;
  api)
    project="${2:?usage: scripts/mutation/mutation.sh api <project> [output]}"
    out="${3:-$root/StrykerOutput/api}"
    rm -rf "$out" && mkdir -p "$out" && out="$(cd "$out" && pwd)"
    config="$root/stryker-config.api.json"
    cd "$root/tests/Foundry.IntegrationTest"
    mutate=()
    while IFS= read -r pattern; do
      [[ -n "$pattern" ]] && mutate+=(--mutate "$pattern")
    done <<< "${MUTATE:-}"
    since=()
    empty=()
    if [[ -n "${SINCE:-}" ]]; then since=("--since:$SINCE"); empty=(--allow-empty); fi
    dotnet tool run dotnet-stryker --skip-version-check --config-file "$config" --project "$project.csproj" \
      --output "$out" "${mutate[@]}" "${since[@]}"
    python3 "$summary" --threshold "$threshold" "${empty[@]}" --label "${LABEL:-$project, from the API tests}" \
      "$out/reports/mutation-report.json"
    ;;
  since)
    target="${2:?usage: scripts/mutation/mutation.sh since <target> [output]}"
    out="${3:-$root/StrykerOutput/since}"
    rm -rf "$out" && mkdir -p "$out" && out="$(cd "$out" && pwd)"
    cd "$root/tests/Foundry.UnitTest"
    useful="$root/scripts/mutation/useful_tests.py"
    known=()
    if [[ -n "${MAIN_REPORT:-}" && -n "${CHANGED:-}" ]]; then
      known=(--main "$MAIN_REPORT" --changed "$CHANGED")
      list_tests "$out/tests.json"
    fi
    reports=()
    for project in Foundry.Domain Foundry.Application; do
      config=stryker-config.json
      choice=3 # every test
      if [[ ${#known[@]} -gt 0 ]]; then
        choice=0
        python3 "$useful" select --project "$project" "${known[@]}" --tests "$out/tests.json" --config stryker-config.json \
          --output "$out/$project.config.json" --selected "$out/$project.tests.json" --base "$target" || choice=$?
      fi
      case "$choice" in
        0) config="$out/$project.config.json" ;;
        3) ;;
        4) continue ;;
        *) exit "$choice" ;;
      esac
      dotnet tool run dotnet-stryker --skip-version-check --config-file "$config" --project "$project.csproj" \
        --since:"$target" --output "$out/$project"
      report="$out/$project/reports/mutation-report.json"
      if [[ "$choice" == 0 ]]; then
        # The survivors that a test left out may kill: a second run, with these tests only.
        again=0
        python3 "$useful" doubts "${known[@]}" --selected "$out/$project.tests.json" --tests "$out/tests.json" \
          --config stryker-config.json --output "$out/$project.again.json" --mutate "$out/$project.mutate.txt" "$report" || again=$?
        [[ "$again" == 0 || "$again" == 4 ]] || exit "$again"
        if [[ "$again" == 0 ]]; then
          mutate=()
          while IFS= read -r pattern; do mutate+=(--mutate "$pattern"); done < "$out/$project.mutate.txt"
          dotnet tool run dotnet-stryker --skip-version-check --config-file "$out/$project.again.json" --project "$project.csproj" \
            --output "$out/again-$project" "${mutate[@]}"
          python3 "$useful" confirm "$report" "$out/again-$project/reports/mutation-report.json"
        fi
        python3 "$useful" owned "${known[@]}" "$report"
      fi
      reports+=("$report")
    done
    if [[ ${#reports[@]} == 0 ]]; then
      echo "Neither a source file nor a test left to run: no mutant to test."
      exit 0
    fi
    changed=() # an empty run passes only when neither Domain nor Application changed
    if [[ -n "${CHANGED:-}" ]]; then changed=(--changed "$CHANGED"); fi
    python3 "$summary" --threshold "$threshold" "${changed[@]}" --label "Domain + Application, changed since $target" "${reports[@]}"
    ;;
  *)
    echo "unknown mode: $mode (plan, part, api or since)" >&2
    exit 2
    ;;
esac
