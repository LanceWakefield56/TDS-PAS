# BrightPAS 0.87.0 (ADR 0104) – Linux container image built from source.
#   docker build -f deploy/docker/Dockerfile -t brightpas:0.87.0 .
# Two parts in one image: the website (default) and the database tool for the "db-init" job (Setup database / admin).
FROM node:22-bookworm-slim AS ui
WORKDIR /src/src/Platform/BrightPAS.Web
COPY src/Platform/BrightPAS.Web/Localisation ./Localisation
COPY src/Platform/BrightPAS.Web/ClientApp/package.json src/Platform/BrightPAS.Web/ClientApp/package-lock.json ./ClientApp/
RUN cd ClientApp && npm ci --silent
COPY src/Platform/BrightPAS.Web/ClientApp ./ClientApp
RUN cd ClientApp && npm run build --silent

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
COPY --from=ui /src/src/Platform/BrightPAS.Web/wwwroot ./src/Platform/BrightPAS.Web/wwwroot
RUN dotnet publish src/Platform/BrightPAS.Web -c Release -o /out/web --nologo -v q \
 && dotnet publish src/Installer/BrightPAS.Setup -c Release -r linux-x64 --self-contained -p:PublishSingleFile=true -p:PublishTrimmed=false -o /out/setup --nologo -v q

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
# Non-root user, no shell tools added, NZ time zone data, port 8080 (TLS ends at the ingress / load balancer).
ENV TZ=Pacific/Auckland \
    ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DataProtection__KeysPath=/var/lib/brightpas/keys \
    Hosting__PlainHealthProbes=true \
    DOTNET_gcServer=1
# The base image already has the NZ time zone data; nothing extra is installed.
RUN mkdir -p /var/lib/brightpas/keys && chown -R app:app /var/lib/brightpas
WORKDIR /app
COPY --from=build --chown=root:root /out/web ./
COPY --from=build --chown=root:root /out/setup/Setup /usr/local/bin/brightpas-setup
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "BrightPAS.Web.dll"]
