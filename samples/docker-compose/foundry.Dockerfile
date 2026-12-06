# Foundry.Api and Foundry.Cli as Native AOT binaries for linux, built in the .NET SDK image.
# Build context: the repository root (the projects embed files from foundry-app, foundry-cli and foundry-infrastructure):
#   docker build -f samples/docker-compose/foundry.Dockerfile --target api .
# Native AOT does not cross-compile: the build runs on the target architecture (TARGETARCH picks amd64 or arm64).
FROM mcr.microsoft.com/dotnet/sdk:10.0-noble AS build
ARG TARGETARCH
RUN apt-get update \
 && apt-get install -y --no-install-recommends clang zlib1g-dev \
 && rm -rf /var/lib/apt/lists/*
WORKDIR /src
COPY global.json ./
COPY dotnet/ dotnet/
COPY foundry-infrastructure/src/main/resources/schema/ foundry-infrastructure/src/main/resources/schema/
COPY foundry-app/src/main/resources/i18n/ foundry-app/src/main/resources/i18n/
COPY foundry-cli/src/main/resources/i18n/ foundry-cli/src/main/resources/i18n/
RUN case "$TARGETARCH" in amd64) echo linux-x64 ;; arm64) echo linux-arm64 ;; *) echo "unsupported $TARGETARCH" >&2; exit 1 ;; esac > /rid
RUN --mount=type=cache,target=/root/.nuget/packages \
    dotnet publish dotnet/src/Foundry.Api -c Release -r "$(cat /rid)" -o /out/api
RUN --mount=type=cache,target=/root/.nuget/packages \
    dotnet publish dotnet/src/Foundry.Cli -c Release -r "$(cat /rid)" -o /out/cli

# curl only serves the container health check.
FROM mcr.microsoft.com/dotnet/runtime-deps:10.0-noble AS runtime
RUN apt-get update \
 && apt-get install -y --no-install-recommends curl \
 && rm -rf /var/lib/apt/lists/*
USER app
WORKDIR /app

FROM runtime AS api
USER root
RUN mkdir -p /data/decisions && chown app:app /data/decisions
USER app
COPY --from=build --chown=app:app /out/api/ ./
EXPOSE 8080 4317 4318
ENTRYPOINT ["/app/Foundry.Api"]

FROM runtime AS cli
COPY --from=build --chown=app:app /out/cli/ ./
ENTRYPOINT ["/app/foundry"]
