#!/usr/bin/env bash
# The tag of the next release, from the Conventional Commits since the last one (cliff.toml): v0.2.0, or for a prerelease
# its next alpha, v0.2.0-alpha.1 then v0.2.0-alpha.2. Fails when no commit follows the last release.
# Usage: release-tag.sh <prerelease: true|false>
set -euo pipefail
prerelease="$1"
next=$(git cliff --bumped-version)
if git rev-parse --quiet --verify "refs/tags/$next" > /dev/null; then
  echo "::error::No Conventional Commit since ${next}: nothing to release." >&2
  exit 1
fi
if [[ "$prerelease" != true ]]; then
  echo "$next"
  exit 0
fi
last=$(git tag --list "$next-alpha.*" --sort=-version:refname | head -n 1)
echo "$next-alpha.$((${last##*-alpha.} + 1))"
