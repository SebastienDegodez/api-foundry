"""Gives Stryker.NET only the tests a --since run needs, then settles the verdicts that this choice could falsify.

--since leaves out the mutants of unchanged files, not the tests: Stryker still runs each test alone to capture its
coverage, once per project it mutates, whatever the number of mutants. The complete report of main already tells which
tests cover which file, so:

    python3 scripts/mutation/useful_tests.py select --project <name> --main <report> --changed <file> --tests <list> --config <stryker config> \
        --output <config> --selected <file>
        writes the Stryker configuration with a filter on the useful tests, and their ids. Exit 3 (run every test) when
        the report of main is not about the tests of this build, or when no known test covers the change; exit 4 (nothing
        to run) when neither the project nor a test changed.
    python3 scripts/mutation/useful_tests.py settle --main <report> --changed <file> --selected <file> <report> ...
        in a file left unchanged, a mutant that main detected and that now survives without all its killers having run
        keeps the verdict of main.

Useful for a project: the tests that cover one of its changed source files, those that name the types of a new one, and
those of a changed test file (the scenarios beside a file of steps, the tests that name a helper). <list> is what the test assembly prints with
`-list full/json -preEnumerateTheories`; an id depends on the path of the assembly, so the report of CI is recognised in CI.
A useful test missing here can only leave a mutant alive by mistake, never kill one.
"""
import argparse
import json
import os
import re
import sys

from merge import files_of, identity
from paths import REPOSITORY, repository_path, under

UNIT = "tests/Foundry.UnitTest/"
GENERATED = UNIT + "obj/Release/net10.0/"  # where the build writes the C# of each .feature
NAMESPACE = "Foundry.UnitTest."
DETECTED = {"Killed", "Timeout"}
BROAD = 0.1  # covered by more than this share of the tests (shared or static code): only its killers tell something
RECOGNISED = 0.8  # share of the tests of the report that the build must have
EVERY_TEST = 3
NOTHING_TO_RUN = 4


def mutants_of(report):
    return [mutant for content in files_of(report).values() for mutant in content.get("mutants", [])]


def tests_of(mutant):
    return set(mutant.get("coveredBy") or []), set(mutant.get("killedBy") or [])


def recognised(main, tests):
    known = set().union(*(covered for covered, _ in map(tests_of, mutants_of(main))))
    present = known & {test["ID"] for test in tests}
    return bool(known) and len(present) >= RECOGNISED * len(known)


def text_of(root, path):
    source = under(root, path)
    if not os.path.isfile(source):
        return ""
    with open(source, encoding="utf-8-sig") as text:
        return text.read()


def declared(text):
    """Names of the types a C# file declares."""
    return set(re.findall(r"\b(?:class|record|struct|interface|enum)\s+(?!class\b|struct\b)(\w+)", text))


class UnitTests:
    """The tests of the build, found from the files of Foundry.UnitTest."""

    def __init__(self, tests, root):
        self.root = root
        self.classes = {}
        for test in tests:
            self.classes.setdefault(test["Class"], set()).add(test["ID"])
        self.sources = {}
        for folder, folders, names in os.walk(under(root, UNIT)):
            folders[:] = [name for name in folders if name not in ("bin", "obj", "StrykerOutput")]
            for name in names:
                if name.endswith(".cs"):
                    path = os.path.relpath(os.path.join(folder, name), os.path.realpath(root)).replace(os.sep, "/")
                    self.sources[path] = text_of(root, path)

    def held_by(self, text):
        namespace = re.search(r"^\s*namespace\s+([\w.]+)", text, re.MULTILINE)
        names = {f"{namespace[1]}.{name}" for name in declared(text)} if namespace else set()
        return set().union(*(self.classes.get(name, set()) for name in names))

    def scenarios_beside(self, path):
        folder = NAMESPACE + path[len(UNIT):].rpartition("/")[0].replace("/", ".") + "."
        return set().union(*(ids for name, ids in self.classes.items() if name.startswith(folder) and name.endswith("Feature")))

    def of_file(self, path):
        """The tests a file holds: those of its classes, or the scenarios beside a file of steps."""
        text = self.sources.get(path, "")
        return self.held_by(text) | (self.scenarios_beside(path) if "[Binding]" in text else set())

    def of_scenarios(self, path):
        return self.held_by(text_of(self.root, GENERATED + path[len(UNIT):] + ".cs"))

    def naming(self, types):
        """The tests of the files that name one of these types."""
        if not types:
            return set()
        named = re.compile(r"\b(?:" + "|".join(sorted(types)) + r")\b")
        return set().union(*(self.of_file(path) for path, text in self.sources.items() if named.search(text)))


def of_changed_test(path, unit):
    if path.endswith(".feature"):
        return unit.of_scenarios(path)
    return unit.of_file(path) or unit.naming(declared(unit.sources.get(path, "")))


def select(main, changed, tests, root, project):
    files, unit = files_of(main), UnitTests(tests, root)
    selected = set()
    for path in changed:
        if path.startswith(f"src/{project}/") and path.endswith(".cs"):
            for covered, killers in map(tests_of, files.get(path, {}).get("mutants", [])):
                selected |= killers if len(covered) > BROAD * len(tests) else covered | killers
            if path not in files:
                selected |= unit.naming(declared(text_of(root, path)))
        elif path.startswith(UNIT) and path.endswith((".cs", ".feature")):
            selected |= of_changed_test(path, unit)
    return selected & {test["ID"] for test in tests}


def touches(project, changed):
    return any(path.startswith(f"src/{project}/") and path.endswith(".cs") for path in changed)


def configuration(config, tests, selected):
    names = sorted({f"{test['Class']}.{test['Method']}" for test in tests if test["ID"] in selected})
    settings = dict(config["stryker-config"], **{"test-case-filter": "|".join(f"FullyQualifiedName~{name}" for name in names)})
    return {"stryker-config": settings}


def settle(report, main, changed, selected):
    known = {(path, *identity(mutant)): mutant for path, content in files_of(main).items() if path not in changed
             for mutant in content.get("mutants", []) if mutant.get("status") in DETECTED}
    files = {}
    for path, content in files_of(report).items():
        mutants = []
        for mutant in content.get("mutants", []):
            before = known.get((path, *identity(mutant)))
            # One killer left out is enough to doubt: main also counts as killers tests that failed beside the real one.
            killers = tests_of(before)[1] if before else set()
            unproven = before and mutant.get("status") in ("Survived", "NoCoverage") and not (killers and killers <= selected)
            mutants.append(before if unproven else mutant)
        files[path] = dict(content, mutants=mutants)
    return dict(report, files=files)


def read(path):
    with open(path, encoding="utf-8") as source:
        return json.load(source)


def write(path, content):
    with open(path, "w", encoding="utf-8") as target:
        json.dump(content, target)


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    commands = parser.add_subparsers(dest="command", required=True)
    for name in ("select", "settle"):
        command = commands.add_parser(name)
        command.add_argument("--main", required=True, type=repository_path, help="last complete JSON report of main")
        command.add_argument("--changed", required=True, type=repository_path, help="paths changed since that report, one per line")
        command.add_argument("--selected", required=True, type=repository_path, help="ids of the useful tests (JSON)")
    for option in ("--tests", "--config", "--output"):
        commands.choices["select"].add_argument(option, required=True, type=repository_path)
    commands.choices["select"].add_argument("--project", required=True, choices=("Foundry.Domain", "Foundry.Application"))
    commands.choices["settle"].add_argument("reports", nargs="+", type=repository_path, help="reports of the run, rewritten")
    arguments = parser.parse_args(argv)
    report = read(arguments.main)
    with open(arguments.changed, encoding="utf-8") as source:
        changed = [line.strip() for line in source if line.strip()]
    if arguments.command == "settle":
        selected = set(read(arguments.selected))
        for path in arguments.reports:
            write(path, settle(read(path), report, changed, selected))
        return 0
    tests = read(arguments.tests)
    if not recognised(report, tests):
        print(f"{arguments.project}: the report of main is not about the tests of this build, every test runs.")
        return EVERY_TEST
    selected = select(report, changed, tests, REPOSITORY, arguments.project)
    if not selected and touches(arguments.project, changed):
        print(f"{arguments.project}: no known test covers the change, every test runs.")
        return EVERY_TEST
    if not selected:
        print(f"{arguments.project}: neither the project nor its tests changed, nothing to run.")
        return NOTHING_TO_RUN
    write(arguments.output, configuration(read(arguments.config), tests, selected))
    write(arguments.selected, sorted(selected))
    print(f"{arguments.project}: {len(selected)} useful tests of {len(tests)}.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
