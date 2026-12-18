# API Foundry MCP: the MCP gateway of reShapr (Apache License 2.0), under API Foundry's name. Only the gateway (proxy)
# changes; the control plane is reShapr's own image, used as is, without its web interface.
# What changes: the elicitation pages (Qute templates, read from the application jar when the gateway starts) and the
# gateway icon, in place inside the jars of the Quarkus fast-jar layout: Quarkus indexes its resources per jar at
# build time (quarkus/quarkus-application.dat), so a file can replace an existing entry but never add a new one.
# See docs/adr/adr-001-api-foundry-mcp-on-reshapr.md.
# Build context: the repository root (the logo comes from docs/brand):
#   docker build -f deploy/mcp/Dockerfile -t api-foundry-mcp:dev .
# Test: bash deploy/mcp/image.test.sh
ARG RESHAPR_PROXY=docker.io/reshapr/reshapr-proxy:1.3.0@sha256:61fc5c9544958a556cb2cd721bcbad46f3cc54dca7df5e28773443527e346e81

FROM ${RESHAPR_PROXY} AS reshapr

# The gateway image has a Java runtime but no jar tool: a JDK patches the two jars.
FROM docker.io/library/eclipse-temurin:25-jdk-alpine@sha256:22edbb1021420ae6e248519d1af07577742314d67d4c60fcbb2e285b7e47fa78 AS patch
WORKDIR /work
COPY --from=reshapr /deployments/app/ app/
COPY --from=reshapr /deployments/quarkus/generated-bytecode.jar quarkus/
COPY deploy/mcp/templates/ resources/templates/
COPY docs/brand/lockup-light.svg lockup.svg
# A transparent 1x1 PNG in place of the reShapr icon: the pages draw the API Foundry lockup inline, so that no page
# names the icon's path.
RUN set -eu \
 && sed -i -e '/@API_FOUNDRY_LOCKUP@/{r lockup.svg' -e 'd}' resources/templates/base.html \
 && mkdir -p resources/web/static/assets generated/META-INF/resources/static/assets \
 && echo 'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==' \
    | base64 -d > resources/web/static/assets/reshapr-icon.png \
 && cp resources/web/static/assets/reshapr-icon.png generated/META-INF/resources/static/assets/ \
 && jar=$(ls app/reshapr-*.jar) \
 && for entry in templates/base.html templates/ElicitationController/complete.html \
      templates/ElicitationController/configError.html templates/ElicitationController/error.html \
      templates/ElicitationController/form.html templates/ElicitationController/tokenError.html \
      web/static/assets/reshapr-icon.png; do \
      unzip -l "$jar" "$entry" > /dev/null || { echo "$entry is not in $jar: the base image changed" >&2; exit 1; }; \
    done \
 && unzip -l quarkus/generated-bytecode.jar META-INF/resources/static/assets/reshapr-icon.png > /dev/null \
 && (cd resources && jar uf "../$jar" templates web) \
 && (cd generated && jar uf ../quarkus/generated-bytecode.jar META-INF)

FROM ${RESHAPR_PROXY}
ARG REVISION=unknown
COPY --from=patch /work/app/ /deployments/app/
COPY --from=patch /work/quarkus/generated-bytecode.jar /deployments/quarkus/generated-bytecode.jar
COPY LICENSE /licenses/LICENSE
COPY deploy/mcp/NOTICE /licenses/NOTICE
# The user of the reShapr image (185, not root), stated so that no layer above can change it.
USER 185
# The banner names reShapr in the logs.
ENV QUARKUS_BANNER_ENABLED=false
LABEL org.opencontainers.image.title="API Foundry MCP" \
      org.opencontainers.image.description="The MCP server of API Foundry, built on the reShapr MCP gateway" \
      org.opencontainers.image.licenses="Apache-2.0" \
      org.opencontainers.image.source="https://github.com/sebastiendegodez/api-foundry" \
      org.opencontainers.image.documentation="https://github.com/sebastiendegodez/api-foundry/blob/main/docs/adr/adr-001-api-foundry-mcp-on-reshapr.md" \
      org.opencontainers.image.revision="${REVISION}" \
      org.opencontainers.image.vendor="API Foundry" \
      org.opencontainers.image.base.name="docker.io/reshapr/reshapr-proxy:1.3.0" \
      org.opencontainers.image.base.digest="sha256:61fc5c9544958a556cb2cd721bcbad46f3cc54dca7df5e28773443527e346e81" \
      name="api-foundry-mcp" \
      summary="API Foundry MCP" \
      description="The MCP server of API Foundry, built on the reShapr MCP gateway" \
      io.k8s.display-name="API Foundry MCP" \
      io.k8s.description="The MCP server of API Foundry, built on the reShapr MCP gateway"
