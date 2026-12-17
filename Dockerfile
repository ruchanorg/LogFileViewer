# Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY LogViewer/LogViewer.csproj LogViewer/
RUN dotnet restore LogViewer/LogViewer.csproj
COPY LogViewer/ LogViewer/
RUN dotnet publish LogViewer/LogViewer.csproj -c Release -o /app/publish /p:UseAppHost=false

# Run
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .
# config/ holds logfolders.json and the data-protection keys; mount a volume so they survive redeploys.
# Mount the central log folder (e.g. /srv/logs on the host) read-only at /logs, the default LogRoot.
# To use another path inside the container, set the LogRoot environment variable and mount there instead.
RUN mkdir -p /app/config && chown -R $APP_UID /app/config
USER $APP_UID
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_FORWARDEDHEADERS_ENABLED=true
EXPOSE 8080
VOLUME ["/app/config"]
ENTRYPOINT ["dotnet", "LogViewer.dll"]
