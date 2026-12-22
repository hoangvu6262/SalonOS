FROM mcr.microsoft.com/dotnet/sdk:10.0.400 AS build
WORKDIR /source
COPY global.json ./
COPY server/ server/
RUN dotnet publish server/src/SalonOS.Worker/SalonOS.Worker.csproj -c Release -o /out
FROM mcr.microsoft.com/dotnet/aspnet:10.0.10
WORKDIR /app
COPY --from=build /out .
RUN mkdir /keys && chown $APP_UID /keys
USER $APP_UID
ENTRYPOINT ["dotnet", "SalonOS.Worker.dll"]
