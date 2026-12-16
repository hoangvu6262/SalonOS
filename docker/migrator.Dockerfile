FROM mcr.microsoft.com/dotnet/sdk:10.0.302 AS build
WORKDIR /source
COPY global.json ./
COPY server/ server/
RUN dotnet publish server/tools/SalonOS.DatabaseMigrator/SalonOS.DatabaseMigrator.csproj -c Release -o /out
FROM mcr.microsoft.com/dotnet/runtime:10.0.10
WORKDIR /app
COPY --from=build /out .
COPY database/migrations/ database/migrations/
USER $APP_UID
ENTRYPOINT ["dotnet", "SalonOS.DatabaseMigrator.dll"]
