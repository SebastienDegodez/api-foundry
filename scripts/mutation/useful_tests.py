"""Gives Stryker.NET only the tests a --since run needs, then finds the survivors that this choice could falsify.

--since leaves out the mutants of unchanged files, not the tests: Stryker still runs each test alone to capture its
coverage, once per project it mutates, whatever the number of mutants. The complete report of main already tells which
tests cover which file, so:

    python3 scripts/mutation/useful_tests.py select --project <name> --main <report> --changed <file> --tests <list> --config <stryker config> \
        --output <config> --selected <file> [--base <commit>]
        writes the Stryker configuration with a filter on the useful tests and the mutants they are for, and the ids of
        these tests. Exit 3 (run every test) when
        the report of main is not about the tests of this build, or when no known test covers the change; exit 4 (nothing
        to run) when neither the project nor a test changed, or when the change decides no mutant.
    python3 scripts/mutation/useful_tests.py doubts --main <report> --changed <file> --tests <list> --config <stryker config> \
        --selected <file> --output <config> --mutate <file> <report>
        a mutant of an unchanged file that main detects may survive only because its killers were left out, one of a
        file missing from the report of main because any test was, and one of a new file because the tests that name the
        users of its types were: writes the Stryker configuration with those tests and the spans of these mutants, for a second run. Exit 4 without any.
    python3 scripts/mutation/useful_tests.py confirm <report> <second report>
        gives the survivors that the second run detects their new verdict. No verdict is ever taken from main.
    python3 scripts/mutation/useful_tests.py owned --main <report> --changed <file> <report>
        leaves out of the score the survivors that main already has in the files left unchanged.

Useful for a project: the tests that cover one of its changed source files, those that name the types of a new one (for
an internal type, which few tests name, also those that cover a file of the project that uses it), and those of a changed
test file (the scenarios that use a file of steps, the tests that name a helper), unless its documentation (///) alone
changed since <commit>. A few rows of a test of hundreds that cover a file the others do not are left out unless they kill something there: Stryker counts a test that hangs as
covering everything, and the filter, which goes by method, would bring back every row. <list> is what the test assembly prints with
`-list full/json -preEnumerateTheories`; an id depends on the path of the assembly, so the report of CI is recognised in CI.
The mutants: every one of a changed source file; in the other files, those whose verdict a changed test may change, as the
report of main tells: it covers them, and no unchanged test is known to kill them. --since alone does not hold that line: when a test hangs while Stryker captures its coverage, Stryker takes it as
covering everything, and one such test in a changed file brings back every mutant of the project.
A useful test missing here can only leave a mutant alive by mistake, never kill one.
"""
import argparse
import json
import os
import re
import subprocess
import sys
from collections import Counter

from merge import files_of, identity, united
from paths import REPOSITORY, inside, repository_path, under
from rescue import mutate, spans
from summary import is_mapped

UNIT = "tests/Foundry.UnitTest/"
GENERATED = UNIT + "obj/Release/net10.0/"  # where the build writes the C# of each .feature
FEATURE = ".feature"
NAMESPACE = "Foundry.UnitTest."
DETECTED = {"Killed", "Timeout"}
UNDETECTED = {"Survived", "NoCoverage"}
GAP = "\0"
GROUPS = (r"(?<!\\)\((?:\\.|[^()\\])*\)", r"(?<!\\)\[(?:\\.|[^\]\\])*\]", r"\{[^{}]*\}")  # of a step pattern
NO_CODE = re.compile(r"""//.*|/\*[\s\S]*?\*/|("{3,})[\s\S]*?\1|@"(?:[^"]|"")*"|"(?:\\.|[^"\\\n])*"|'(?:\\.|[^'\\\n])+'""")  # comments, then the forms of a text
BROAD = 0.1  # covered by more than this share of the tests (shared or static code): only its killers tell something
MANY_ROWS = 100  # a test of so many rows (one per seed) runs the same code in each
STRAY = 0.1  # under this share of its rows, those that cover a file do not tell that the test uses it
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


def without_documentation(text):
    """The lines of a C# text without those of its documentation (///), the only comments told apart from a text with certainty."""
    return [line for line in text.splitlines() if not line.lstrip().startswith("///")]


def text_at(base, path):
    """The text of a file in a commit, or None when that commit does not have it."""
    shown = subprocess.run(["git", "show", f"{base}:{path}"], cwd=REPOSITORY, capture_output=True, check=False)
    return shown.stdout.decode("utf-8-sig") if shown.returncode == 0 else None


def without_documentation_alone(changed, root, before):
    """The changed paths without the C# files of Foundry.UnitTest whose documentation alone changed: they run as they did."""
    def same(path):
        old = before(path) if path.startswith(UNIT) and path.endswith(".cs") else None
        return old is not None and without_documentation(old) == without_documentation(text_of(root, path))
    return [path for path in changed if not same(path)]


def declared(text):
    """Names of the types a C# file declares: its comments and its texts are left out, where « the interface of » or the
    schema a test reads declares nothing, and its private types, which no other file can name."""
    code = NO_CODE.sub(" ", text)
    code = re.sub(r"\bprivate\s+(?:(?:static|sealed|abstract|readonly|partial|ref)\s+)*(?:class|record|struct|interface|enum)\b", "", code)
    return set(re.findall(r"\b(?:class|record|struct|interface|enum)\s+(?!class\b|struct\b)(\w+)", code))


def literals_of(attribute):
    return [literal.replace('""', '"') for literal in re.findall(r'"((?:\\.|""|[^"\\])*)"', attribute)]


def without_groups(pattern):
    """The pattern with a GAP for each group, set of characters and {parameter}, from the innermost out."""
    before = None
    while before != pattern:
        before = pattern
        for group in GROUPS:
            pattern = re.sub(group, GAP, pattern)
    return pattern


def words_of(attribute):
    """The longest text that every step this binding matches contains: the pattern without its groups and signs."""
    flat = without_groups(GAP.join(literals_of(attribute)))  # a group may span the constants between two literals
    if "|" in flat:
        return ""
    flat = re.sub(r"\\[A-Za-z]", GAP, flat)
    flat = re.sub(r"(?:\\.|[^\\])[?*]", GAP, flat)  # a character that may be missing
    flat = re.sub(r"[\^$+]|(?<!\\)\.", GAP, flat)
    flat = " ".join(GAP if "/" in word else word for word in flat.split(" "))  # this/that
    pieces = re.sub(r"\\(.)", r"\1", flat).split(GAP)
    return max(pieces, key=len).strip()


def binding(attribute):
    """What a step of this binding matches: its regular expression when it is one plain literal, else its longest text."""
    literal = re.fullmatch(r'\(\s*@"(\^(?:[^"]|"")*\$)"\s*\)', attribute.strip())
    try:
        return re.compile(literal[1].replace('""', '"') if literal else re.escape(words_of(attribute)))
    except re.error:  # a sign that .NET reads and Python does not
        return re.compile(re.escape(words_of(attribute)))


def bindings_of(text):
    """The step bindings of a C# file."""
    return [binding(attribute) for attribute in
            re.findall(r"^\s*\[(?:Given|When|Then|StepDefinition)\b(.*?)\]\s*(?://.*)?$", text, re.MULTILINE | re.DOTALL)]


def filled(step, columns, row):
    for column in columns:
        step = step.replace(f"<{column}>", row[column])
    return step


def steps_of(feature):
    """The lines of a feature without their first word, an outline giving one line per row of its tables."""
    lines = [line.strip() for line in feature.splitlines()]
    rows, header = [], None
    for line in lines:
        cells = [cell.strip() for cell in line.strip("|").split("|")] if line.startswith("|") else None
        if cells and header:
            rows.append(dict(zip(header, cells)))
        header = (header or cells) if cells else None
    steps = set()
    for step in (line.partition(" ")[2] for line in lines if not line.startswith("|")):
        columns = set(re.findall(r"<([^<>]+)>", step))
        values = [row for row in rows if columns <= row.keys()] if columns else []
        steps |= {filled(step, columns, row) for row in values} or {step}
    return steps


def tags_of(text):
    """The tags its classes of steps are scoped to, or none when one of them serves every scenario."""
    classes = re.findall(r"^\[Binding\]\s*((?:^\[[^\n]*\]\s*)*)", text, re.MULTILINE)
    tags = [re.findall(r'^\[Scope\(Tag = "([^"]+)"\)\]', attributes, re.MULTILINE) for attributes in classes]
    return set().union(*tags) if all(tags) else set()


class UnitTests:
    """The tests of the build, found from the files of Foundry.UnitTest."""

    def __init__(self, tests, root):
        self.root = root
        self.classes = {}
        for test in tests:
            self.classes.setdefault(test["Class"], set()).add(test["ID"])
        self.sources = {}
        self.features = {}
        self.tags = {}
        for folder, folders, names in os.walk(under(root, UNIT)):
            folders[:] = [name for name in folders if name not in ("bin", "obj", "StrykerOutput")]
            for name in names:
                path = os.path.relpath(os.path.join(folder, name), os.path.realpath(root)).replace(os.sep, "/")
                if name.endswith(".cs"):
                    self.sources[path] = text_of(root, path)
                elif name.endswith(FEATURE):
                    text = text_of(root, path)
                    self.features[path] = steps_of(text)
                    self.tags[path] = set(re.findall(r"(?<!\S)@(\S+)", text))
        self.words = {path: set(re.findall(r"\w+", text)) for path, text in self.sources.items()}

    def held_by(self, text):
        namespace = re.search(r"^\s*namespace\s+([\w.]+)", text, re.MULTILINE)
        names = {f"{namespace[1]}.{name}" for name in declared(text)} if namespace else set()
        return set().union(*(self.classes.get(name, set()) for name in names))

    def scenarios_of_steps(self, path):
        """The scenarios that use one of the steps of a file or run its hooks, and those beside it unless its tags tell which it serves."""
        text = self.sources[path]
        hooked = re.search(r"\[(?:Before|After|StepArgumentTransformation)", text)
        if "Scope(" not in text and hooked:
            return set().union(*(ids for name, ids in self.classes.items() if name.endswith("Feature")))
        bindings, tags = bindings_of(text), tags_of(text)
        if tags:
            served = [feature for feature in self.features if tags & self.tags[feature]]
            return set().union(*(self.of_scenarios(feature) for feature in served if hooked or self.uses(feature, bindings)))
        return self.scenarios_beside(path).union(*(self.of_scenarios(feature) for feature in self.features if self.uses(feature, bindings)))

    def uses(self, feature, bindings):
        return any(each.search(step) for each in bindings for step in self.features[feature])

    def scenarios_beside(self, path):
        folder = NAMESPACE + path[len(UNIT):].rpartition("/")[0].replace("/", ".") + "."
        return set().union(*(ids for name, ids in self.classes.items() if name.startswith(folder) and name.endswith("Feature")))

    def of_file(self, path):
        """The tests a file holds: those of its classes, or the scenarios that use a file of steps."""
        text = self.sources.get(path, "")
        return self.held_by(text) | (self.scenarios_of_steps(path) if "[Binding]" in text else set())

    def of_scenarios(self, path):
        return self.held_by(text_of(self.root, GENERATED + path[len(UNIT):] + ".cs"))

    def reaching(self, path):
        """The tests of a file and those of every file that uses its types, directly or through another helper."""
        reached, waiting = set(), [path]
        while waiting:
            path = waiting.pop()
            if path not in reached:
                reached.add(path)
                types = declared(self.sources.get(path, ""))
                waiting += [other for other, words in self.words.items() if types & words]
        return set().union(*map(self.of_file, reached))

    def naming(self, types):
        """The tests of the files that name one of these types."""
        return set().union(*(self.of_file(path) for path, words in self.words.items() if types & words))


def of_changed_test(path, unit):
    if path.endswith(FEATURE):
        return unit.of_scenarios(path)
    return unit.reaching(path)


def users_of(path, root):
    """Path -> text of the files of the project that use the types of this source file, when it is internal: a test seldom names those."""
    text = text_of(root, path)
    if not re.search(r"^internal\b", text, re.MULTILINE):
        return {}
    types, project = declared(text), "/".join(path.split("/")[:2])
    others = [os.path.join(project, os.path.relpath(os.path.join(folder, name), under(root, project))).replace(os.sep, "/")
              for folder, _, names in os.walk(under(root, project)) if not re.search(r"[/\\](?:bin|obj)(?:[/\\]|$)", folder)
              for name in names if name.endswith(".cs")]
    texts = {other: text_of(root, other) for other in others if other != path}
    return {other: content for other, content in texts.items() if types & set(re.findall(r"\w+", content))}


def without_strays(covered, killers, tests):
    """The tests that cover a file, without the few rows of a test of many rows that kill nothing there."""
    method = {test["ID"]: (test["Class"], test["Method"]) for test in tests}
    rows, there = Counter(method.values()), Counter(method[test] for test in covered if test in method)
    return killers | {test for test in covered if test in method and not (
        rows[method[test]] >= MANY_ROWS and there[method[test]] < STRAY * rows[method[test]])}


def covering(content, tests):
    """The tests that cover a file of the report of main."""
    covered, killers = set(), set()
    for around, killing in map(tests_of, content.get("mutants", [])):
        covered |= set() if len(around) > BROAD * len(tests) else around
        killers |= killing
    return without_strays(covered, killers, tests)


def of_changed_source(path, known, unit, tests, root):
    """The tests that cover a source file in the report of main, or those that name the types of a new one or, when internal, cover its users."""
    if path in known:
        return covering(known[path], tests)
    selected = unit.naming(declared(text_of(root, path)))
    for user, text in users_of(path, root).items():
        selected |= covering(known.get(user, {}), tests) or unit.naming(declared(text))
    return selected


def around_new(path, unit, root):
    """Every test that may reach a new source file: those that name its types or, when internal, the types that use it."""
    return unit.naming(declared(text_of(root, path)).union(*map(declared, users_of(path, root).values())))


def select(main, changed, tests, root, project):
    known, unit = files_of(main), UnitTests(tests, root)
    selected = set()
    for path in changed:
        if path.startswith(f"src/{project}/") and path.endswith(".cs"):
            selected |= of_changed_source(path, known, unit, tests, root)
        elif path.startswith(UNIT) and path.endswith((".cs", FEATURE)):
            selected |= of_changed_test(path, unit)
    return selected & {test["ID"] for test in tests}


def sources_of(project, changed):
    return [path for path in changed if path.startswith(f"src/{project}/") and path.endswith(".cs")]


def in_doubt(mutant, changed_tests):
    """Whether these tests may change the verdict of main: they cover the mutant, and no other test is known to kill it."""
    covered, killers = tests_of(mutant)
    tested = mutant.get("status") in DETECTED | UNDETECTED
    return tested and bool((covered | killers) & changed_tests) and killers <= changed_tests  # a timeout names no killer


def retested(main, changed, tests, root):
    """Path -> mutants of the unchanged files whose verdict in the report of main a changed test may change.

    A renamed test has a new id: the tests of the report that the build no longer has stand for it."""
    unit = UnitTests(tests, root)
    fresh = set().union(*(of_changed_test(path, unit) for path in changed
                          if path.startswith(UNIT) and path.endswith((".cs", FEATURE))))
    known = set().union(*(covered | killers for covered, killers in map(tests_of, mutants_of(main))))
    doubtful = fresh | (known - {test["ID"] for test in tests})
    found = {path: [mutant for mutant in content.get("mutants", []) if in_doubt(mutant, doubtful)]
             for path, content in files_of(main).items() if path not in changed}
    return {path: mutants for path, mutants in found.items() if mutants}


def mutated(main, changed, tests, root, project):
    """The --mutate options of the run. None for new tests alone: the report of main does not know what they cover."""
    sources = [f"**/{path}" for path in sources_of(project, changed) if text_of(root, path)]
    return sources + spans(retested(main, changed, tests, root), root, project)


def method(test):
    """What the filter of Stryker takes whole, every row of a theory with it."""
    return f"{test['Class']}.{test['Method']}"


def names_of(tests, selected):
    return sorted({method(test) for test in tests if test["ID"] in selected})


def configuration(config, names, mutants=None):
    settings = dict(config["stryker-config"], **{"test-case-filter": "|".join(f"FullyQualifiedName~{name}" for name in names)})
    if mutants:
        settings["mutate"] = list(mutants)
    return {"stryker-config": settings}


def detectors(before, unknown, existing):
    """The tests that may detect a mutant that survives: those of main, any when its file is unknown to main."""
    if before:
        covered, killers = tests_of(before)
        return (killers or covered) & existing
    return existing if unknown else set()


def doubts(report, main, changed, selected, existing, around=lambda path: set()):
    """The survivors that a test left out of this run may kill, with these tests: the mutants of unchanged files that main detected or
    does not know, and those of a new file, which only the tests around it may reach."""
    reported = files_of(main)
    known = {(path, *identity(mutant)): mutant for path, content in reported.items() if path not in changed
             for mutant in content.get("mutants", []) if mutant.get("status") in DETECTED}
    found = {}
    for path, content in files_of(report).items():
        unknown = path not in reported and path not in changed
        near = around(path) & existing if path in changed and path not in reported else set()
        for mutant in content.get("mutants", []):
            key = (path, *identity(mutant))
            left_out = (detectors(known.get(key), unknown, existing) | near) - selected
            if left_out and mutant.get("status") in UNDETECTED:
                found[key] = left_out
    return found


def owned(report, main, changed):
    """The report without the survivors that main already has in the unchanged files: this change did not let them through."""
    survivors = {(path, *identity(mutant)) for path, content in files_of(main).items() if path not in changed
                 for mutant in content.get("mutants", []) if mutant.get("status") in UNDETECTED}
    files = {path: dict(content, mutants=[
        dict(mutant, status="Ignored") if mutant.get("status") in UNDETECTED and (path, *identity(mutant)) in survivors else mutant
        for mutant in content.get("mutants", [])]) for path, content in files_of(report).items()}
    return dict(report, files=files)


def confirm(report, second):
    """The report, each survivor that the second run detects taking its new verdict."""
    if not is_mapped(report):  # left as it is: summary.py refuses it
        return report
    detected = {(path, *identity(mutant)): mutant for path, content in files_of(second).items()
                for mutant in content.get("mutants", []) if mutant.get("status") in DETECTED}
    files = {}
    for path, content in files_of(report).items():
        files[path] = dict(content, mutants=[
            detected.get((path, *identity(mutant)), mutant) if mutant.get("status") in UNDETECTED else mutant
            for mutant in content.get("mutants", [])])
    return dict(report, files=files, testFiles=united(report, second))


def read(path):
    with open(inside(path), encoding="utf-8") as source:
        return json.load(source)


def write(path, content):
    with open(inside(path), "w", encoding="utf-8") as target:
        json.dump(content, target)


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    commands = parser.add_subparsers(dest="command", required=True)
    for name in ("select", "doubts"):
        command = commands.add_parser(name)
        command.add_argument("--main", required=True, type=repository_path, help="last complete JSON report of main")
        command.add_argument("--changed", required=True, type=repository_path, help="paths the run mutates or tests anew, one per line")
        command.add_argument("--selected", required=True, type=repository_path, help="ids of the useful tests (JSON)")
        for option in ("--tests", "--config", "--output"):
            command.add_argument(option, required=True, type=repository_path)
    commands.choices["select"].add_argument("--project", required=True, choices=("Foundry.Domain", "Foundry.Application"))
    commands.choices["select"].add_argument("--base", help="commit the change starts from: a test file whose documentation (///) alone changed since is left out")
    commands.choices["doubts"].add_argument("--mutate", required=True, type=repository_path, help="the mutants to test again, one span per line")
    commands.choices["doubts"].add_argument("report", type=repository_path, help="report of the run")
    command = commands.add_parser("owned")
    command.add_argument("--main", required=True, type=repository_path, help="last complete JSON report of main")
    command.add_argument("--changed", required=True, type=repository_path, help="paths the run mutates or tests anew, one per line")
    command.add_argument("report", type=repository_path, help="report of the run, rewritten")
    commands.add_parser("confirm").add_argument("reports", nargs=2, type=repository_path, help="report of the run, rewritten, and of the second one")
    arguments = parser.parse_args(argv)
    if arguments.command == "confirm":
        first, second = arguments.reports
        write(first, confirm(read(first), read(second)))
        return 0
    report = read(arguments.main)
    with open(inside(arguments.changed), encoding="utf-8") as source:
        changed = [line.strip() for line in source if line.strip()]
    if arguments.command == "owned":
        write(arguments.report, owned(read(arguments.report), report, changed))
        return 0
    tests = read(arguments.tests)
    if arguments.command == "doubts":
        run = read(arguments.report)
        unit = UnitTests(tests, REPOSITORY)
        found = doubts(run, report, changed, set(read(arguments.selected)), {test["ID"] for test in tests},
                       lambda path: around_new(path, unit, REPOSITORY))
        if not found:
            return NOTHING_TO_RUN
        left_out = set().union(*found.values())
        again = {path: dict(content, mutants=[mutant for mutant in content.get("mutants", []) if (path, *identity(mutant)) in found])
                 for path, content in files_of(run).items()}
        with open(inside(arguments.mutate), "w", encoding="utf-8") as target:
            target.write("".join(f"{span}\n" for span in mutate({"files": again}, (), REPOSITORY)))
        write(arguments.output, configuration(read(arguments.config), names_of(tests, left_out)))
        print(f"{len(found)} survivors that a test left out may kill: tested again with the {len(left_out)} tests left out.")
        return 0
    if not recognised(report, tests):
        print(f"{arguments.project}: the report of main is not about the tests of this build, every test runs.")
        return EVERY_TEST
    if arguments.base:
        changed = without_documentation_alone(changed, REPOSITORY, lambda path: text_at(arguments.base, path))
    selected = select(report, changed, tests, REPOSITORY, arguments.project)
    if not selected and sources_of(arguments.project, changed):
        print(f"{arguments.project}: no known test covers the change, every test runs.")
        return EVERY_TEST
    if not selected:
        print(f"{arguments.project}: neither the project nor its tests changed, nothing to run.")
        return NOTHING_TO_RUN
    mutants = mutated(report, changed, tests, REPOSITORY, arguments.project)
    if not mutants:
        print(f"{arguments.project}: the changed tests decide no mutant alone, nothing to run.")
        return NOTHING_TO_RUN
    write(arguments.output, configuration(read(arguments.config), names_of(tests, selected), mutants))
    write(arguments.selected, sorted(selected))
    print(f"{arguments.project}: {len(selected)} useful tests of {len(tests)}, on {len(mutants)} file(s) or place(s) of the code.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
