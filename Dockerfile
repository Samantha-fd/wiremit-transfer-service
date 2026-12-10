FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY src/WiremitTransfers.Api/WiremitTransfers.Api.csproj src/WiremitTransfers.Api/
RUN dotnet restore src/WiremitTransfers.Api/WiremitTransfers.Api.csproj
COPY src/WiremitTransfers.Api/ src/WiremitTransfers.Api/
RUN dotnet publish src/WiremitTransfers.Api/WiremitTransfers.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
ENTRYPOINT ["dotnet", "WiremitTransfers.Api.dll"]
