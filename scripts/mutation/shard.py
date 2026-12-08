"""Splits the mutation run from the API tests into shards that run side by side (one CI job each).

Writes a copy of a Stryker config whose `mutate` lists the source files of one shard only. The files of Foundry.Domain
and Foundry.Application are packed by size (a proxy for their number of mutants), largest first, each into the
lightest shard, so the shards take about the same time. The same files in the same order always give the same shards.
"""
import argparse
import json
import os
import sys

PROJECTS = ("src/Foundry.Domain", "src/Foundry.Application")


def sources(root):
    found = []
    for project in PROJECTS:
        for folder, folders, files in os.walk(os.path.join(root, project)):
            folders[:] = sorted(name for name in folders if name not in ("bin", "obj"))
            for name in sorted(files):
                if name.endswith(".cs"):
                    path = os.path.join(folder, name)
                    found.append((os.path.relpath(path, root).replace(os.sep, "/"), os.path.getsize(path)))
    return found


def shards(files, count):
    loads = [[0, index, []] for index in range(count)]
    for path, size in sorted(files, key=lambda item: (-item[1], item[0])):
        lightest = min(loads, key=lambda load: (load[0], load[1]))
        lightest[0] += size
        lightest[2].append(path)
    return [sorted(load[2]) for load in loads]


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", default=".")
    parser.add_argument("--config", required=True, help="the Stryker config to copy")
    parser.add_argument("--count", type=int, required=True)
    parser.add_argument("--index", type=int, required=True, help="0-based")
    parser.add_argument("--output", required=True)
    arguments = parser.parse_args(argv)
    if not 0 <= arguments.index < arguments.count:
        print(f"shard {arguments.index} is outside 0..{arguments.count - 1}", file=sys.stderr)
        return 2
    config = json.load(open(arguments.config, encoding="utf-8"))
    mine = shards(sources(arguments.root), arguments.count)[arguments.index]
    settings = config["stryker-config"]
    settings["mutate"] = ["**/" + path for path in mine]
    if "solution" in settings:  # the copy is written elsewhere: its solution must not depend on the folder it is read from
        settings["solution"] = os.path.abspath(os.path.join(arguments.root, settings["solution"]))
    with open(arguments.output, "w", encoding="utf-8") as output:
        json.dump(config, output, indent=2)
    print(f"Shard {arguments.index + 1}/{arguments.count}: {len(mine)} source files")
    return 0


if __name__ == "__main__":
    sys.exit(main())
