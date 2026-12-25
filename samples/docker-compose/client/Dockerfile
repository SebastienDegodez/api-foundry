# foundry client generate, with the Kiota of the production API image: the command line's own image does not carry it.
# "api" and "cli" are the images of the services foundry-api and foundry-cli (additional_contexts in compose.yaml).
FROM api AS api
FROM cli
COPY --from=api /usr/local/bin/kiota /usr/local/bin/kiota
# The caller (--user) has no home: Kiota unpacks in /tmp.
ENV HOME=/tmp DOTNET_BUNDLE_EXTRACT_BASE_DIR=/tmp DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1 \
    KIOTA_OFFLINE_ENABLED=true KIOTA_CLI_TELEMETRY_OPTOUT=true
WORKDIR /work
