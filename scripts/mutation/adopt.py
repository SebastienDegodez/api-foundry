"""Brings the report of main up to date with what the pull requests merged since already measured, without a Stryker run.

Each pull request mutated its own change (mutation.yml keeps its reports as an artifact). For every commit of main after
the one of the report, in order: the files the commit changed take the results of its pull request, and so do the mutants
its tests ran again (scripts/mutation/merge.py), when its run read the same source as main has: another pull request may
have changed the file in between. A changed file left without a result leaves the report, with a warning, rather than
keeping one that no longer matches the source: the next pull request that changes it, or the complete run of Sunday,
brings it back.

    python3 scripts/mutation/adopt.py --main <report> --since <commit> [--to <commit>] \
        --repository <owner/name> --output <report>
        needs `git` with the history of main, and `gh` with a token that reads the pull requests and the artifacts.
"""
import argparse
import json
import re
import subprocess
import sys
import time
import zipfile
from io import BytesIO

from merge import TESTED, files_of, merge
from paths import inside, repository_path

COMMIT = "[0-9a-f]{40}"
ARTIFACT = "mutation-incremental"
REPORT = re.compile(r"(?:^|/)Foundry\.[^/]+/reports/mutation-report\.json$")  # not again-Foundry.*, the second run
WAITS = (0, 5, 15)  # seconds
MUTATED = ("src/Foundry.Domain/", "src/Foundry.Application/")
MEASURED = (*MUTATED, "tests/Foundry.UnitTest/")


def output_of(*command):
    return subprocess.run(command, capture_output=True, check=True).stdout


def commits_after(commit, last):
    """The commits of main after this one up to the last, the oldest first."""
    return output_of("git", "rev-list", "--first-parent", "--reverse", f"{commit}..{last}").decode().split()


def changed_by(commit):
    paths = output_of("git", "-c", "core.quotePath=false", "diff", "--name-only", "--no-renames", f"{commit}^1", commit)
    return paths.decode().splitlines()


def source_at(commit, path):
    """The text of a file at a commit, None when it is not there."""
    found = subprocess.run(["git", "show", f"{commit}:{path}"], capture_output=True, check=False)
    return found.stdout.decode() if found.returncode == 0 else None


def reports_in(archive):
    """The reports of the --since run in the zip of its artifact, one per project."""
    with zipfile.ZipFile(BytesIO(archive)) as content:
        return [json.loads(content.read(name)) for name in content.namelist() if REPORT.search(name)]


def reports_of_pull_request(repository, commit):
    """The reports of the last run on the pull request this commit merged; none without a pull request or a run."""
    def ask(path):
        return json.loads(output_of("gh", "api", f"repos/{repository}/{path}"))

    heads = set()
    for wait in WAITS:  # GitHub may need a moment to link a new commit to its pull request
        time.sleep(wait)
        heads = {pull["head"]["sha"] for pull in ask(f"commits/{commit}/pulls") if pull.get("merge_commit_sha") == commit}
        if heads:
            break
    for run in (run for head in heads for run in ask(f"actions/workflows/mutation.yml/runs?event=pull_request&head_sha={head}")["workflow_runs"]):
        for artifact in ask(f"actions/runs/{run['id']}/artifacts")["artifacts"]:
            if artifact["name"] == ARTIFACT and not artifact["expired"]:
                reports = reports_in(output_of("gh", "api", f"repos/{repository}/actions/artifacts/{artifact['id']}/zip"))
                if reports:
                    return reports
    return []


def of_same_source(report, commit, changed, source_at):
    """The report without the files that tell nothing here, nor those the commit has with another text."""
    files = {path: content for path, content in files_of(report).items()
             if (path in changed or any(mutant.get("status") in TESTED for mutant in content.get("mutants", [])))
             and content.get("source") == source_at(commit, path)}
    return dict(report, files=files)


def adopt(report, commits, changed_by, reports_of, source_at):
    """The report of main after these commits."""
    for commit in commits:
        changed = changed_by(commit)
        if any(path.startswith(MEASURED) for path in changed):
            reports = [of_same_source(each, commit, changed, source_at) for each in reports_of(commit)]
            report = merge(report, reports, changed)
            print(f"{commit[:8]}: {len(changed)} files changed, {len(reports)} reports adopted.")
            for path in changed:
                if path.startswith(MUTATED) and path.endswith(".cs") and path not in report["files"] and source_at(commit, path) is not None:
                    print(f"::warning title=Mutation::{path} has no result since {commit[:8]}: it left the report of main.")
    return report


def matching(pattern):
    """An argparse type: a text of exactly this form, as it goes to a command."""
    def check(text):
        if not re.fullmatch(pattern, text):
            raise argparse.ArgumentTypeError(f"{text} is not of the form {pattern}")
        return text
    return check


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--main", required=True, type=repository_path, help="report of main")
    parser.add_argument("--since", required=True, type=matching(COMMIT), help="the commit of that report")
    parser.add_argument("--to", default="HEAD", type=matching(f"HEAD|{COMMIT}"), help="the last commit to adopt (HEAD)")
    parser.add_argument("--repository", required=True, type=matching(r"[\w-]+/[\w.-]+"), help="owner/name on GitHub")
    parser.add_argument("--output", required=True, type=repository_path)
    arguments = parser.parse_args(argv)
    with open(inside(arguments.main), encoding="utf-8") as source:
        report = json.load(source)
    adopted = adopt(report, commits_after(arguments.since, arguments.to), changed_by,
                    lambda commit: reports_of_pull_request(arguments.repository, commit), source_at)
    with open(inside(arguments.output), "w", encoding="utf-8") as target:
        json.dump(adopted, target)
    return 0


if __name__ == "__main__":
    sys.exit(main())
