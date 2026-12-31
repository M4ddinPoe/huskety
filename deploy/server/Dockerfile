# Huskety-Server als Multi-Arch-Image (linux/amd64 und linux/arm64, z. B. fuer einen Raspberry Pi).
# Build-Kontext ist das Repo-Wurzelverzeichnis:
#   docker build -f deploy/server/Dockerfile -t huskety-server .
#   docker buildx build --platform linux/amd64,linux/arm64 -f deploy/server/Dockerfile .

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG TARGETARCH
# Beim Release aus dem Tag gesetzt, sonst gilt die Version aus Directory.Build.props.
ARG VERSION=
WORKDIR /src

COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/Huskety.Domain/ src/Huskety.Domain/
COPY src/Huskety.Contracts/ src/Huskety.Contracts/
COPY src/Huskety.Server.Application/ src/Huskety.Server.Application/
COPY src/Huskety.Server.Infrastructure/ src/Huskety.Server.Infrastructure/
COPY src/Huskety.Server.Api/ src/Huskety.Server.Api/

RUN case "$TARGETARCH" in \
        arm64) RID=linux-arm64 ;; \
        *) RID=linux-x64 ;; \
    esac \
    && dotnet publish src/Huskety.Server.Api/Huskety.Server.Api.csproj \
        --configuration Release --runtime "$RID" --no-self-contained --output /app \
        ${VERSION:+-p:Version=$VERSION}

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app ./

# Nur HTTP, HTTPS uebernimmt der Reverse Proxy.
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
# Schluessel fuer ASP.NET Data Protection (verschluesselte ntfy-Tokens). Als Volume einbinden und mitsichern.
RUN mkdir -p /data/keys && chown "$APP_UID" /data/keys
VOLUME /data/keys
USER $APP_UID
# Ohne curl: Der Server fragt sein eigenes /health ab und endet mit 0 (gesund) oder 1.
HEALTHCHECK --interval=30s --timeout=15s --start-period=60s --retries=3 \
    CMD ["dotnet", "Huskety.Server.Api.dll", "--health-check"]
ENTRYPOINT ["dotnet", "Huskety.Server.Api.dll"]
