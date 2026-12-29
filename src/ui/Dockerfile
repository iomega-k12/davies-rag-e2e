# Built from this folder: docker compose build ui
# Build
FROM node:24.24.0-alpine3.25 AS build
WORKDIR /source
COPY package.json package-lock.json ./
# Exactly the versions of the lock file. The cache keeps the packages between builds.
RUN --mount=type=cache,target=/root/.npm npm ci --no-audit --no-fund
COPY . .
RUN npm run build

# Run. This image of nginx works without administrator rights.
FROM nginxinc/nginx-unprivileged:1.30.6-alpine3.24
ENV API_ADDRESS=http://api:8080
COPY nginx/default.conf.template /etc/nginx/templates/
COPY --from=build /source/dist /usr/share/nginx/html
