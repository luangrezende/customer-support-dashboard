# Demo image: the API serves the built UI, so a single container runs the whole app.
FROM node:24-slim AS web
WORKDIR /src/frontend
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY frontend/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /src
COPY backend/ backend/
RUN dotnet publish backend/src/SupportDesk.Api -c Release -o /out --nologo

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=api /out ./
COPY --from=web /src/frontend/dist ./wwwroot
RUN mkdir -p /data && chown "$APP_UID" /data
USER $APP_UID

# Seeded on first start, and refreshed around the current time once the sample data is three hours old and nobody
# has changed anything for half an hour. The database lives in the container, so a redeploy also starts over.
# The platform's edge proxy terminates TLS and is the only way in, hence TrustAllProxies. It overwrites X-Real-IP
# with the client address but passes a client's own X-Forwarded-For through, so X-Real-IP names the client.
ENV ASPNETCORE_ENVIRONMENT=Production \
    ConnectionStrings__SupportDesk="Data Source=/data/supportdesk.db" \
    Seeding__Enabled=true \
    Demo__RefreshAfterHours=3 \
    Assist__Mode=Rules \
    ForwardedHeaders__TrustAllProxies=true \
    ForwardedHeaders__ForwardedForHeaderName=X-Real-IP

EXPOSE 8080
CMD ["sh", "-c", "exec dotnet SupportDesk.Api.dll --urls http://0.0.0.0:${PORT:-8080}"]
