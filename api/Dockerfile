# api/Dockerfile — bygges med løsningens rod som context: docker compose build (eller docker build -f api/Dockerfile .)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY api/api.csproj api/
RUN dotnet restore api/api.csproj
COPY . .
RUN dotnet publish api/api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
# Databaser og filer ligger i volumes. Mapperne ejes af non-root-brugeren, så nye volumes arver rettighederne.
RUN mkdir -p /app/app_dbs /app/app_files && chown -R $APP_UID /app/app_dbs /app/app_files
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=5000
ENV TZ=Europe/Copenhagen
EXPOSE 5000
ENTRYPOINT ["dotnet", "api.dll"]
