#!/usr/bin/env bash
# Mutation testing of Foundry.Domain and Foundry.Application against Foundry.UnitTest with Stryker.NET (Microsoft
# Testing Platform runner), with one combined score and the share of mutants killed by a Gherkin scenario.
#
#   scripts/mutation/mutation.sh full [output]            one Stryker run on Foundry.Mutation.slnx (stryker-config.json at the
#                                                root): every mutant of both projects, one report. CI runs it on main.
#   scripts/mutation/mutation.sh since <target> [output]  only the mutants of the files changed since <target> (a pull
#                                                request). Stryker 5.2.0 --since misreads every file as a test file in
#                                                solution mode, so this mode runs project by project (config in
#                                                tests/Foundry.UnitTest) and combines the reports.
#   scripts/mutation/mutation.sh api <project> [output]   the complementary run, from tests/Foundry.IntegrationTest
#                                                (Docker needed), on one project (Stryker captures the coverage of every
#                                                test once per project mutated): Foundry.Infrastructure against all the
#                                                integration tests (stryker-config.integration.json), any other project
#                                                (Foundry.Api; Foundry.Domain or Foundry.Application for the survivors of
#                                                the unit run, scripts/mutation/rescue.py) against the API tests
#                                                (stryker-config.api.json). CI runs it, gate in mutation-api.yml. MUTATE,
#                                                one glob per line, replaces the files it mutates (a shard, the changed
#                                                files, or the survivors). LABEL names them.
#
# THRESHOLD (default 90) is the combined score under which the script fails; a run that mapped no test always fails.
set -euo pipefail

mode="${1:?usage: scripts/mutation/mutation.sh full|since <target>|api <project> [output]}"
root="$(cd "$(dirname "$0")/../.." && pwd)"
threshold="${THRESHOLD:-90}"
summary="$root/scripts/mutation/summary.py"
# Stryker.NET is pinned in .config/dotnet-tools.json: a global install of another version maps no test to its
# mutants under the MTP runner and reports a wrong, very low score.
(cd "$root" && dotnet tool restore >/dev/null)
echo "Stryker.NET $(cd "$root" && dotnet tool list --local | awk '$1 == "dotnet-stryker" {print $2}') (pinned)"

case "$mode" in
  full)
    out="${2:-$root/StrykerOutput/full}"
    rm -rf "$out" && mkdir -p "$out" && out="$(cd "$out" && pwd)"
    cd "$root"
    dotnet tool run dotnet-stryker --skip-version-check --output "$out"
    python3 "$summary" --threshold "$threshold" "$out/reports/mutation-report.json"
    ;;
  api)
    project="${2:?usage: scripts/mutation/mutation.sh api <project> [output]}"
    out="${3:-$root/StrykerOutput/api}"
    rm -rf "$out" && mkdir -p "$out" && out="$(cd "$out" && pwd)"
    config="$root/stryker-config.api.json"
    if [ "$project" = Foundry.Infrastructure ]; then config="$root/stryker-config.integration.json"; fi
    cd "$root/tests/Foundry.IntegrationTest"
    mutate=()
    while IFS= read -r pattern; do
      [ -n "$pattern" ] && mutate+=(--mutate "$pattern")
    done <<< "${MUTATE:-}"
    dotnet tool run dotnet-stryker --skip-version-check --config-file "$config" --project "$project.csproj" \
      --output "$out" "${mutate[@]}"
    python3 "$summary" --threshold "$threshold" --label "${LABEL:-$project, from the integration tests}" \
      "$out/reports/mutation-report.json"
    ;;
  since)
    target="${2:?usage: scripts/mutation/mutation.sh since <target> [output]}"
    out="${3:-$root/StrykerOutput/since}"
    rm -rf "$out" && mkdir -p "$out" && out="$(cd "$out" && pwd)"
    cd "$root/tests/Foundry.UnitTest"
    reports=()
    for project in Foundry.Domain Foundry.Application; do
      dotnet tool run dotnet-stryker --skip-version-check --project "$project.csproj" --since:"$target" \
        --output "$out/$project"
      reports+=("$out/$project/reports/mutation-report.json")
    done
    python3 "$summary" --threshold "$threshold" --label "Domain + Application, changed since $target" "${reports[@]}"
    ;;
  *)
    echo "unknown mode: $mode (full, api or since)" >&2
    exit 2
    ;;
esac
