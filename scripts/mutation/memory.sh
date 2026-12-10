#!/usr/bin/env bash
# Keeps the last complete mutation reports of main on the `memory` branch, the store of the Mutation workflows.
#
#   scripts/mutation/memory.sh load <folder> [path]         copies <path> (default mutation) of origin/memory into
#                                                           <folder> (nothing if the branch does not exist yet); exit 0
#                                                           either way.
#   scripts/mutation/memory.sh save <folder> <sha> [path]   writes the files of <folder> as <path> (default mutation) in
#                                                           one new commit that keeps the other folders of the branch,
#                                                           and force-pushes it to memory: the branch holds one commit
#                                                           only, so the repository does not grow with each run. Two
#                                                           runs can save at the same time (mutation and mutation-api):
#                                                           the push is leased on the commit read, and retried on top
#                                                           of the new one. Only the runs on main save.
set -euo pipefail

action="${1:?usage: scripts/mutation/memory.sh load|save <folder> [sha] [path]}"
folder="${2:?usage: scripts/mutation/memory.sh load|save <folder> [sha] [path]}"
branch=memory

fetch() {
  git fetch --quiet --depth 1 origin "+refs/heads/$branch:refs/remotes/origin/$branch" 2>/dev/null
}

case "$action" in
  load)
    path="${3:-mutation}"
    mkdir -p "$folder"
    if ! fetch; then
      echo "No $branch branch yet: no complete report of main to start from."
      exit 0
    fi
    if ! git cat-file -e "origin/$branch:$path" 2>/dev/null; then
      echo "No $path on $branch yet: no complete report of main to start from."
      exit 0
    fi
    git archive "origin/$branch" "$path" | tar -x -C "$folder" --strip-components 1
    echo "Loaded $path from $branch: $(cat "$folder/sha.txt" 2>/dev/null || echo 'unknown commit')"
    ;;
  save)
    sha="${3:?usage: scripts/mutation/memory.sh save <folder> <sha> [path]}"
    path="${4:-mutation}"
    index="$(mktemp)" && rm -f "$index" # git writes it; an empty file is not an index
    trap 'rm -f "$index"' EXIT
    export GIT_INDEX_FILE="$index"
    for attempt in 1 2 3 4 5; do
      if fetch; then
        lease="$(git rev-parse "origin/$branch")"
        git read-tree "origin/$branch"
        git rm --cached --quiet -r --ignore-unmatch -- "$path"
      else
        lease=""
        git read-tree --empty
      fi
      for file in "$folder"/*; do
        blob="$(git hash-object -w "$file")"
        git update-index --add --cacheinfo "100644,$blob,$path/$(basename "$file")"
      done
      tree="$(git write-tree)"
      commit="$(git -c user.name='github-actions[bot]' -c user.email='41898282+github-actions[bot]@users.noreply.github.com' \
        commit-tree "$tree" -m "mutation: complete reports of main ($path at $sha)")"
      if git push --quiet --force-with-lease="$branch:$lease" origin "$commit:refs/heads/$branch"; then
        echo "Saved $path to $branch: $commit"
        exit 0
      fi
      echo "The $branch branch moved during the save (attempt $attempt): retrying on top of it."
      sleep $((attempt * 5))
    done
    echo "Could not save $path to $branch." >&2
    exit 1
    ;;
  *)
    echo "unknown action: $action (load or save)" >&2
    exit 2
    ;;
esac
