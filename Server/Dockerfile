# Build from the repository root, because the server compiles the game's own rules source:
#   docker build -f Server/Dockerfile -t p25-server .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Game/Project25/Assets/_Project/Scripts/Core Game/Project25/Assets/_Project/Scripts/Core
COPY Game/Project25/Assets/_Project/Scripts/Application/KnockoutSeries.cs Game/Project25/Assets/_Project/Scripts/Application/KnockoutSeries.cs
COPY Game/Project25/Assets/_Project/Scripts/Application/LocalMatch.cs Game/Project25/Assets/_Project/Scripts/Application/LocalMatch.cs
COPY Server Server
RUN dotnet publish Server/Game.Server.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://0.0.0.0:8080
ENV P25_DATA_DIR=/data
VOLUME /data
EXPOSE 8080
ENTRYPOINT ["dotnet", "Game.Server.dll"]
