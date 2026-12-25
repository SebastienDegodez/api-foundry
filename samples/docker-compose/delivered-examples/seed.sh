#!/bin/sh
# Writes the delivered examples of claims-team once: a journal already there is the team's, never rewritten.
set -eu
decisions=/data/decisions
journal="$decisions/claims-team/delivered-examples.jsonl"
if [ -e "$journal" ]; then
  echo "delivered examples: already there"
  exit 0
fi
mkdir -p "$decisions/claims-team"
cp /delivered-examples/underwriting-cases.jsonl "$journal"
# Foundry runs as 1654 (the chiseled image's app user) and writes in this volume.
chown 1654:1654 "$decisions" "$decisions/claims-team" "$journal"
echo "delivered examples: written"
