"""Prints, for each test of a Stryker report, the mutants it kills and those it alone kills (TESTSTAT lines)."""
import collections
import json
import sys

report = json.load(open(sys.argv[1], encoding="utf-8"))
names = {}
for path, test_file in report.get("testFiles", {}).items():
    for test in test_file.get("tests", []):
        names[test["id"]] = test.get("name", test["id"])
kills = collections.Counter()
alone = collections.Counter()
covers = collections.Counter()
for source in report.get("files", {}).values():
    for mutant in source.get("mutants", []):
        for test in mutant.get("coveredBy") or []:
            covers[test] += 1
        if mutant.get("status") not in ("Killed", "Timeout"):
            continue
        killers = mutant.get("killedBy") or []
        for test in killers:
            kills[test] += 1
        if len(set(killers)) == 1:
            alone[killers[0]] += 1
for test in sorted(set(names) | set(kills) | set(covers)):
    print(f"TESTSTAT\t{names.get(test, test)}\t{test[:12]}\t{covers[test]}\t{kills[test]}\t{alone[test]}")
statuses = collections.Counter(m.get("status") for s in report.get("files", {}).values() for m in s.get("mutants", []))
print("STATUS\t" + json.dumps(statuses))
