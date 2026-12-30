#!/bin/bash
# Imports the simulation of the OpenAI-compatible endpoint and the sample contracts into Microcks with its CLI, then
# keeps watching the files: a change of a contract re-imports it. Its health check is the first import, whose success is
# the readiness of Microcks (its image ships no shell nor curl to check itself).
set -euo pipefail
export HOME=/tmp   # the CLI keeps its context in $HOME/.config; the image's user cannot write at /
microcks_url="${MICROCKS_URL:-http://microcks:8080}"

echo "waiting for Microcks at $microcks_url"
for _ in $(seq 60); do
  # Microcks runs without authentication: the login only records the context the other commands read.
  microcks login "$microcks_url" --username sample --password sample >/dev/null 2>&1 && break
  sleep 2
done
microcks context "$microcks_url" >/dev/null

files=/seed/microcks/openai-ai-engine.yaml:true
for contract in /seed/contracts/*.yaml /seed/contracts/*.graphql /seed/contracts/*.proto; do files="$files,$contract:true"; done
# A GraphQL schema or a .proto file holds no example: they come from a file of their own, after it.
for examples in /seed/microcks/*.examples.yaml; do files="$files,$examples:false"; done

microcks import "$files"
touch /tmp/imported
exec microcks import "$files" --watch
