#!/bin/bash
# Imports the simulation of the OpenAI-compatible endpoint and the sample contracts into Microcks, then stays up:
# its health check is the readiness of Microcks, whose image ships no shell nor curl to check itself.
set -euo pipefail
microcks="${MICROCKS_URL:-http://microcks:8080}"

echo "waiting for Microcks at $microcks"
for _ in $(seq 120); do
  curl -fs --max-time 5 "$microcks/api/services?page=0&size=1" >/dev/null && break
  sleep 2
done
curl -fs --max-time 5 "$microcks/api/services?page=0&size=1" >/dev/null || { echo "Microcks did not answer in time" >&2; exit 1; }

import() {
  echo "importing $1"
  curl -fsS -F "file=@$1" "$microcks/api/artifact/upload?mainArtifact=true" >/dev/null
  echo
}
import /seed/microcks/openai-ai-engine.yaml
for contract in /seed/contracts/*.yaml; do import "$contract"; done

curl -fs "$microcks/api/services?page=0&size=50" | grep -o '"name":"[^"]*"' | sort -u
touch /tmp/seeded
exec sleep infinity
