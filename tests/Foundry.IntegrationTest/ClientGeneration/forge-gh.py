#!/usr/bin/env python3
"""The gh of the runs of SdkRegenerationRun: the REST calls of regenerate.yml, kept in the files of FORGE_STATE; the call the file
interrupted names (its method and the end of its path) fails once, as an answer 502 or the end of the job there would."""
import json, os, re, subprocess, sys

state = os.environ["FORGE_STATE"]
arguments = sys.argv[1:]
if os.environ.get("GH_TOKEN") != "ci-token" or arguments[:1] != ["api"]:
    sys.exit("gh: not signed in, or not an api call: " + " ".join(arguments))


def kept(name):
    place = os.path.join(state, name)
    return json.load(open(place)) if os.path.exists(place) else []


def keep(name, value):
    json.dump(value, open(os.path.join(state, name), "w"))


method, jq, fields, path = "GET", None, {}, None
rest = iter(arguments[1:])
for argument in rest:
    if argument in ("--method", "-X"):
        method = next(rest)
    elif argument == "--jq":
        jq = next(rest)
    elif argument in ("-f", "-F"):
        name, value = next(rest).split("=", 1)
        fields[name] = open(value[1:]).read() if argument == "-F" and value.startswith("@") else value
    elif argument == "--silent":
        pass
    else:
        path = argument
path, _, query = path.partition("?")
asked = dict(pair.split("=", 1) for pair in query.split("&") if pair)
interrupted = os.path.join(state, "interrupted")
if os.path.exists(interrupted) and (method + " " + path).startswith(open(interrupted).read().split(" ")[0] + " ") and open(interrupted).read().split(" ")[1] in path:
    os.remove(interrupted)
    sys.exit("gh: Bad Gateway (HTTP 502)")
repository = "repos/payments-team/acme-payments-sdk-dotnet"
pulls = kept("pulls.json")


def head_of(branch):
    origin = os.path.join(state, "..", "origin.git")
    return subprocess.run(["git", "-C", origin, "rev-parse", branch], text=True, capture_output=True, check=True).stdout.strip()


if (method, path) == ("GET", repository):
    answer = {"default_branch": "main"}
elif (method, path) == ("GET", repository + "/pulls"):
    answer = [pull for pull in reversed(pulls) if pull["state"] == asked["state"] and "payments-team:" + pull["head"] == asked["head"]]
elif (method, path) == ("POST", repository + "/pulls"):
    if os.path.exists(os.path.join(state, "pull-requests-forbidden")):
        sys.exit("gh: GitHub Actions is not permitted to create or approve pull requests. (HTTP 403)")
    if any(pull["state"] == "open" and pull["head"] == fields["head"] for pull in pulls):
        sys.exit("gh: A pull request already exists (HTTP 422)")
    answer = {"number": len(pulls) + 1, "state": "open", "merged_at": None, **fields}
    keep("pulls.json", [*pulls, answer])
    # The workflows of a pull request opened by the token of a workflow wait for an approval.
    keep("runs.json", [*kept("runs.json"), {"head_sha": head_of(fields["head"]), "event": "pull_request", "status": "completed", "conclusion": "action_required"}])
elif method == "PATCH" and re.fullmatch(re.escape(repository) + r"/pulls/\d+", path):
    answer = pulls[int(path.rsplit("/", 1)[1]) - 1]
    answer.update(fields)
    keep("pulls.json", pulls)
elif method == "POST" and path == repository + "/actions/workflows/ci.yml/dispatches":
    keep("started.json", [*kept("started.json"), "ci.yml " + fields["ref"]])
    keep("runs.json", [*kept("runs.json"), {"head_sha": head_of(fields["ref"]), "event": "workflow_dispatch", "status": "queued", "conclusion": None}])
    answer = None
elif (method, path) == ("GET", repository + "/actions/workflows/ci.yml/runs"):
    runs = [run for run in kept("runs.json") if run["head_sha"] == asked["head_sha"]]
    answer = {"total_count": len(runs), "workflow_runs": runs}
else:
    sys.exit("gh: unexpected " + method + " " + path)
if answer is not None:
    text = json.dumps(answer)
    sys.stdout.write(subprocess.run(["jq", "-r", jq], input=text, text=True, capture_output=True, check=True).stdout if jq else text)
