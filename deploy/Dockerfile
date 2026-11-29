# The Clerkwell sync server, built from this repository. Build from the repository's root:
#   docker build -f deploy/Dockerfile -t clerkwell-server .
# Only the server and Core are copied in: the desktop app and its tests stay out of the image.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json .editorconfig Directory.Build.props Directory.Packages.props ./
COPY src/Clerkwell.Core/Clerkwell.Core.csproj src/Clerkwell.Core/
COPY src/Clerkwell.Server/Clerkwell.Server.csproj src/Clerkwell.Server/
RUN dotnet restore src/Clerkwell.Server/Clerkwell.Server.csproj
COPY src/Clerkwell.Core/ src/Clerkwell.Core/
COPY src/Clerkwell.Server/ src/Clerkwell.Server/
RUN dotnet publish src/Clerkwell.Server/Clerkwell.Server.csproj -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# The database lives in /data, a folder on the server kept outside the container (see compose.yaml).
# Only warnings and problems are logged (and starting and stopping), not every request.
ENV CLERKWELL_SERVER_DATA=/data \
    ASPNETCORE_URLS=http://127.0.0.1:5080 \
    DOTNET_gcServer=0 \
    Logging__LogLevel__Default=Warning \
    Logging__LogLevel__Microsoft.Hosting.Lifetime=Information
RUN mkdir -p /data && chown app:app /data
USER app
ENTRYPOINT ["dotnet", "Clerkwell.Server.dll"]
