# syntax=docker/dockerfile:1

# --- Build ---------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:11.0.100-resolute@sha256:df45bb838cf806ad4436aac1bf2246187824dd6b87c7c6d08b35238a33a57112 AS build
WORKDIR /src

COPY NuGet.config ./
COPY vendor/packages/ vendor/packages/
COPY src/Stashographer/Stashographer.csproj src/Stashographer/
COPY vendor/SelfHosted.AppShell/ vendor/SelfHosted.AppShell/
RUN dotnet restore src/Stashographer/Stashographer.csproj

COPY src/ src/
RUN dotnet publish src/Stashographer/Stashographer.csproj -c Release -o /app --no-restore
# .NET 10 ships the Blazor bootstrap scripts as publish-time static assets. Fail the
# image build immediately if restore/publish ever drops them again.
RUN test -f /app/wwwroot/_framework/blazor.web.js

# --- Runtime -------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:11.0.0-resolute@sha256:529e320c926237e4e65460db697c580d8f83c0c573bb340e6846a7e8d46cb8bf AS runtime
ARG SOURCE_REVISION=not-recorded
ARG SOURCE_DIGEST=not-recorded
ENV APPLICATION_SOURCE_REVISION=$SOURCE_REVISION APPLICATION_BUILD_ID=$SOURCE_DIGEST
WORKDIR /app
COPY --from=build /app ./

LABEL org.opencontainers.image.title="Stashographer" \
      org.opencontainers.image.description="Household inventory manager with barcode/ISBN lookup" \
      org.opencontainers.image.licenses="MIT"

# SQLite database and image files live on a mounted volume so data survives restarts.
ENV ConnectionStrings__Default="Data Source=/data/stashographer.db"
ENV Images__RootPath="/data/images"
ENV Stashographer__DataProtectionKeysPath="/data/keys"
ENV Stashographer__EnableApi="false"
ENV Stashographer__EnableMcp="false"
# Household-friendly default matching Daybreak. Override this at runtime when stronger
# protection is required; the plaintext value is never stored in SQLite or logs.
ENV STASHOGRAPHER_ADMIN_PASSWORD="admin"

# Run unprivileged. APP_UID (1654) is defined by the .NET base image; /data must be
# owned by it *before* VOLUME, so Docker seeds fresh named volumes with that ownership.
# Bind mounts keep the host's ownership instead — chown those to 1654 on the host.
RUN mkdir -p /data && chown -R $APP_UID /data
VOLUME /data
USER $APP_UID

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

HEALTHCHECK --interval=30s --timeout=5s --start-period=15s --retries=3 \
    CMD ["dotnet", "Stashographer.dll", "--healthcheck"]

ENTRYPOINT ["dotnet", "Stashographer.dll"]
