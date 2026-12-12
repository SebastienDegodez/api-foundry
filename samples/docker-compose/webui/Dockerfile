# The web page of Foundry (webui/) built by Vite, served by nginx. Build context: the repository root.
FROM node:22-alpine AS build
WORKDIR /webui
COPY webui/package.json webui/package-lock.json webui/.npmrc ./
RUN npm ci --no-audit --no-fund
COPY webui/ ./
RUN npm run build

FROM nginx:1.27-alpine
COPY --from=build /webui/dist/ /usr/share/nginx/html/
COPY samples/docker-compose/webui/default.conf.template /etc/nginx/templates/default.conf.template
COPY samples/docker-compose/webui/40-oidc-meta.sh /docker-entrypoint.d/40-oidc-meta.sh
RUN chmod +x /docker-entrypoint.d/40-oidc-meta.sh
