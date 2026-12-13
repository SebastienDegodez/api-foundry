# The web page of Foundry (webui/) built by Vite, served by nginx. Build context: the repository root.
FROM node:22-alpine AS build
WORKDIR /webui
COPY webui/package.json webui/package-lock.json webui/.npmrc ./
RUN npm ci --no-audit --no-fund --ignore-scripts
COPY webui/ ./
RUN npm run build

# Unprivileged nginx: runs as the nginx user and listens on 8080.
FROM nginxinc/nginx-unprivileged:1.27-alpine
# The built files stay root's, read-only for nginx; 40-oidc-meta.sh writes the page it serves to /tmp.
COPY --from=build /webui/dist/ /usr/share/nginx/html/
COPY samples/docker-compose/webui/default.conf.template /etc/nginx/templates/default.conf.template
COPY --chmod=755 samples/docker-compose/webui/40-oidc-meta.sh /docker-entrypoint.d/40-oidc-meta.sh
