FROM mcr.microsoft.com/dotnet/sdk:10.0.404-noble@sha256:8c6edfb26c85153f236d26efebd9ad349aec403583f343f201ee67838b23658d AS build
WORKDIR /source
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1
COPY global.json Afterform.slnx Directory.Build.props Directory.Packages.props ./
COPY src/Afterform.Web/Afterform.Web.csproj src/Afterform.Web/packages.lock.json src/Afterform.Web/
COPY tests/Afterform.UnitTests/Afterform.UnitTests.csproj tests/Afterform.UnitTests/packages.lock.json tests/Afterform.UnitTests/
COPY tests/Afterform.IntegrationTests/Afterform.IntegrationTests.csproj tests/Afterform.IntegrationTests/packages.lock.json tests/Afterform.IntegrationTests/
RUN dotnet restore Afterform.slnx --locked-mode
COPY src/ src/
COPY tests/Afterform.UnitTests/ tests/Afterform.UnitTests/
COPY tests/Afterform.IntegrationTests/ tests/Afterform.IntegrationTests/
COPY web/ web/
RUN dotnet build Afterform.slnx -c Release --no-restore

FROM build AS verify
ENTRYPOINT ["dotnet"]
CMD ["test", "tests/Afterform.IntegrationTests", "-c", "Release", "--no-build", "--no-restore"]

FROM build AS publish
RUN dotnet publish src/Afterform.Web -c Release --no-build --no-restore -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0.15-noble@sha256:aac50ceef10391e78a899e3d2ccd00bbafa2dcb56ccf4586cbccf00edb84fc21 AS runtime
WORKDIR /app
COPY --from=publish /out .
RUN mkdir -p /var/afterform/media /var/afterform/keys /var/afterform/recovery \
    && chown "$APP_UID:$APP_UID" /var/afterform/media /var/afterform/keys /var/afterform/recovery \
    && chmod 700 /var/afterform/recovery
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Afterform.Web.dll"]
