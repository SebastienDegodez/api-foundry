# Foundry.Api and Foundry.Cli as Native AOT binaries for linux, on Ubuntu's chiseled runtime-deps base: no shell, no
# package manager, no curl, a non-root user (app, UID 1654). The production image (release.yml), the Helm chart
# (deploy/helm/foundry) and the docker compose sample all use it.
# Build context: the repository root:
#   docker build -f deploy/Dockerfile --target api -t foundry:dev .
#   docker build -f deploy/Dockerfile --target binaries --output type=local,dest=out .   # the two executables
# Native AOT does not cross-compile: the build runs on the target architecture (TARGETARCH picks amd64 or arm64).
# InvariantGlobalization is on and no time zone is read, so the base needs neither ICU nor tzdata (no "-extra" variant).
FROM mcr.microsoft.com/dotnet/sdk:10.0-noble AS build
ARG TARGETARCH
ARG VERSION=0.0.0
RUN apt-get update \
 && apt-get install -y --no-install-recommends clang zlib1g-dev \
 && rm -rf /var/lib/apt/lists/*
WORKDIR /src
COPY global.json ./
COPY Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/ src/
# The version of Kiota Foundry pins, embedded in the command line and the host (EP-004-S02).
COPY .config/dotnet-tools.json .config/
# The schema of the report of foundry generate, embedded in the command line.
COPY schemas/ schemas/
RUN case "$TARGETARCH" in amd64) echo linux-x64 ;; arm64) echo linux-arm64 ;; *) echo "unsupported $TARGETARCH" >&2; exit 1 ;; esac > /rid
RUN --mount=type=cache,target=/root/.nuget/packages \
    dotnet publish src/Foundry.Api -c Release -r "$(cat /rid)" -p:Version="$VERSION" -o /out/api
RUN --mount=type=cache,target=/root/.nuget/packages \
    dotnet publish src/Foundry.Cli -c Release -r "$(cat /rid)" -p:Version="$VERSION" -o /out/cli
# The debug symbols stay out of the images; the chiseled base has no shell to create directories, so the writable
# directory of the decision journal is made here and copied with its owner.
RUN rm -f /out/api/*.dbg /out/cli/*.dbg \
 && mkdir -p /out/data/decisions

# The Kiota Foundry pins (.config/dotnet-tools.json), as its official self-contained binary for the target: the host runs it
# to write the first code of an SDK repository (EP-007), without a .NET runtime in the image. The archive is checked against
# its SHA-256 in .config/kiota-binaries.sha256 before it is unzipped (none for this version and RID stops the build), then
# the binary by asking its version.
FROM mcr.microsoft.com/dotnet/sdk:10.0-noble AS kiota
ARG TARGETARCH
RUN apt-get update \
 && apt-get install -y --no-install-recommends unzip jq \
 && rm -rf /var/lib/apt/lists/*
COPY .config/dotnet-tools.json .config/kiota-binaries.sha256 /pins/
WORKDIR /pins
RUN version=$(jq -r '.tools["microsoft.openapi.kiota"].version' dotnet-tools.json) \
 && case "$TARGETARCH" in amd64) rid=linux-x64 ;; arm64) rid=linux-arm64 ;; *) echo "unsupported $TARGETARCH" >&2; exit 1 ;; esac \
 && archive="kiota-${version}-${rid}.zip" \
 && grep -F "  ${archive}" kiota-binaries.sha256 > expected.sha256 \
 && curl --proto =https --tlsv1.2 -fsSL -o "$archive" "https://github.com/microsoft/kiota/releases/download/v${version}/${rid}.zip" \
 && sha256sum -c expected.sha256 \
 && unzip -q "$archive" -d /kiota \
 && chmod 0755 /kiota/kiota \
 && KIOTA_OFFLINE_ENABLED=true /kiota/kiota --version | grep -q "^${version}"

# The web page (webui/), built by Vite. The api image carries it in /app/webui; Foundry serves it when
# FOUNDRY_WEBUI_DIRECTORY names that directory (the Helm chart sets it with oidc.browserSession). Plain files: built on
# the build platform whatever the target.
FROM --platform=$BUILDPLATFORM node:26-alpine AS page
WORKDIR /webui
COPY webui/package.json webui/package-lock.json webui/.npmrc ./
RUN --mount=type=cache,target=/root/.npm npm ci --no-audit --no-fund --ignore-scripts
COPY webui/ ./
RUN npm run build

# The executables alone, for the release assets.
FROM scratch AS binaries
COPY --from=build /out/api/Foundry.Api /foundry-api
COPY --from=build /out/cli/foundry /foundry

FROM mcr.microsoft.com/dotnet/runtime-deps:10.0-noble-chiseled AS runtime
WORKDIR /app
# The base's non-root user, by number so that Kubernetes' runAsNonRoot can check it.
USER 1654

# No HEALTHCHECK: the image has no client to call itself. Kubernetes probes /q/health/{started,live,ready}; the compose
# sample checks the readiness from a curl container (foundry-ready).
FROM runtime AS api
# The program is root's and read only; only the decision journal's directory belongs to the app user.
COPY --from=build --chown=1654:1654 /out/data/ /data/
COPY --from=build /out/api/ ./
COPY --from=page /webui/dist/ ./webui/
# The Kiota of the initialisation of SDK repositories, in the PATH where the host looks for it; without ICU in the base,
# it runs in the invariant culture, as the host does. The root file system is read only under the chart (only /tmp is
# writable): Kiota's home and the extraction of its single-file bundle go to /tmp, and it never checks for an update
# (KIOTA_OFFLINE_ENABLED) nor sends telemetry.
COPY --from=kiota /kiota/kiota /usr/local/bin/kiota
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1 \
    HOME=/tmp \
    DOTNET_BUNDLE_EXTRACT_BASE_DIR=/tmp \
    KIOTA_OFFLINE_ENABLED=true \
    KIOTA_CLI_TELEMETRY_OPTOUT=true
# The host's own default (a relative `decisions`) would land in the read-only /app.
ENV FOUNDRY_DECISIONS_DIRECTORY=/data/decisions
EXPOSE 8080 4317 4318
ENTRYPOINT ["/app/Foundry.Api"]

FROM runtime AS cli
COPY --from=build /out/cli/ ./
ENTRYPOINT ["/app/foundry"]
