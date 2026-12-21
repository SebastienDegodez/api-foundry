#!/usr/bin/env bash
# The SHA-256 of the official Kiota binaries the api image carries (EP-007), in .config/kiota-binaries.sha256 beside the
# version Foundry pins (.config/dotnet-tools.json): one line « <sha256>  kiota-<version>-<rid>.zip » per RID the image is
# built for (linux-x64, linux-arm64), which deploy/Dockerfile checks with sha256sum -c before it unzips the binary.
# Fails when the version pinned has no line for a RID, so that a new version of Kiota is never adopted without its
# fingerprints; with --download, also downloads each binary of that version from its release and checks it.
# Usage: kiota-checksums.sh [--download]
set -euo pipefail
cd "$(dirname "$0")/../.."
version=$(jq -r '.tools["microsoft.openapi.kiota"].version' .config/dotnet-tools.json)
sums=.config/kiota-binaries.sha256
status=0
for rid in linux-x64 linux-arm64; do
  file="kiota-${version}-${rid}.zip"
  if ! grep -Eq "^[0-9a-f]{64}  ${file//./\\.}$" "$sums"; then
    echo "::error file=$sums::no SHA-256 of $file: add the fingerprint of the binary of Kiota $version for $rid" >&2
    status=1
  fi
done
if [[ $status -ne 0 || "${1:-}" != "--download" ]]; then
  exit "$status"
fi
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
for rid in linux-x64 linux-arm64; do
  curl --proto =https --tlsv1.2 -fsSL -o "$work/kiota-${version}-${rid}.zip" "https://github.com/microsoft/kiota/releases/download/v${version}/${rid}.zip"
done
grep -E "  kiota-${version//./\\.}-linux-(x64|arm64)\.zip$" "$sums" > "$work/expected"
(cd "$work" && sha256sum -c expected)
