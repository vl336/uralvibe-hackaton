FROM node:24-bookworm-slim AS web-build
WORKDIR /build/metron/src/Web
RUN npm install --global pnpm@11.25.0
COPY src/Web/package.json src/Web/pnpm-lock.yaml ./
RUN pnpm install --frozen-lockfile
COPY src/Web/ ./
RUN pnpm build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api-build
WORKDIR /build/metron
COPY src/Api/Api.csproj src/Api/
COPY src/Infrastructure/Infrastructure.csproj src/Infrastructure/
COPY src/AnalyticsAgent/AnalyticsAgent.csproj src/AnalyticsAgent/
RUN dotnet restore src/Api/Api.csproj
COPY src/ src/
COPY semantic_layer.yaml ./semantic_layer.yaml
COPY data/hr_synthetic.sqlite data/hr_synthetic.sqlite
RUN dotnet publish src/Api/Api.csproj --configuration Release --output /out --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS api
WORKDIR /app
RUN apt-get update \
    && apt-get install --yes --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
COPY --from=api-build /out ./
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Api.dll"]

FROM caddy:2.11-alpine AS caddy
COPY --from=web-build /build/metron/src/Web/dist /srv
COPY deploy/Caddyfile /etc/caddy/Caddyfile
