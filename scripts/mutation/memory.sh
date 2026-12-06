#!/usr/bin/env bash
# Keeps the last complete mutation report of main on the `memory` branch, the store of the Mutation workflow.
#
#   scripts/mutation/memory.sh load <folder>          copies mutation/ of origin/memory into <folder> (nothing if the
#                                                     branch does not exist yet); exit 0 either way.
#   scripts/mutation/memory.sh save <folder> <sha>    writes the files of <folder> as mutation/ in one new commit and
#                                                     force-pushes it to memory: the branch holds one commit only, so the
#                                                     repository does not grow with each run. Only the run on main saves.
set -euo pipefail

action="${1:?usage: scripts/mutation/memory.sh load|save <folder> [sha]}"
folder="${2:?usage: scripts/mutation/memory.sh load|save <folder> [sha]}"
branch=memory

case "$action" in
  load)
    mkdir -p "$folder"
    if ! git fetch --quiet --depth 1 origin "+refs/heads/$branch:refs/remotes/origin/$branch" 2>/dev/null; then
      echo "No $branch branch yet: no complete report of main to start from."
      exit 0
    fi
    git archive "origin/$branch" mutation | tar -x -C "$folder" --strip-components 1
    echo "Loaded from $branch: $(cat "$folder/sha.txt" 2>/dev/null || echo 'unknown commit')"
    ;;
  save)
    sha="${3:?usage: scripts/mutation/memory.sh save <folder> <sha>}"
    index="$(mktemp)"
    trap 'rm -f "$index"' EXIT
    export GIT_INDEX_FILE="$index"
    git read-tree --empty
    for file in "$folder"/*; do
      blob="$(git hash-object -w "$file")"
      git update-index --add --cacheinfo "100644,$blob,mutation/$(basename "$file")"
    done
    tree="$(git write-tree)"
    commit="$(git -c user.name='github-actions[bot]' -c user.email='41898282+github-actions[bot]@users.noreply.github.com' \
      commit-tree "$tree" -m "mutation: complete report of main at $sha")"
    git push --quiet --force origin "$commit:refs/heads/$branch"
    echo "Saved to $branch: $commit"
    ;;
  *)
    echo "unknown action: $action (load or save)" >&2
    exit 2
    ;;
esac
