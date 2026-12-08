"""Unites the Stryker.NET JSON reports of the shards of one run (disjoint source files) into one report."""
import argparse
import json
import sys


def unite(reports):
    united = dict(reports[0])
    united["files"], united["testFiles"] = {}, {}
    for report in reports:
        for path, content in report.get("files", {}).items():
            if path in united["files"]:
                raise ValueError(f"{path} is in two shards")
            united["files"][path] = content
        united["testFiles"].update(report.get("testFiles", {}))
    return united


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", required=True)
    parser.add_argument("reports", nargs="+")
    arguments = parser.parse_args(argv)
    reports = [json.load(open(path, encoding="utf-8")) for path in arguments.reports]
    with open(arguments.output, "w", encoding="utf-8") as output:
        json.dump(unite(reports), output)
    return 0


if __name__ == "__main__":
    sys.exit(main())
