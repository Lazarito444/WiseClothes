# Web image: build the Angular app, serve the static output with nginx.
# Build from src/web:
#   docker build -t wiseclothes-web .
# The API base URL is compiled in (environments/environment.ts); override
# at build time with:
#   docker build --build-arg API_BASE_URL=https://api.example.com -t wiseclothes-web .
FROM node:24-alpine AS build
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
ARG API_BASE_URL=
RUN if [ -n "$API_BASE_URL" ]; then \
      sed -i "s#apiBaseUrl: '[^']*'#apiBaseUrl: '$API_BASE_URL'#" src/environments/environment.ts; \
    fi \
    && npm run build

FROM nginx:alpine AS final
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/web/browser /usr/share/nginx/html
EXPOSE 80
