FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY src/KasiStreetFootball.Core/KasiStreetFootball.Core.csproj src/KasiStreetFootball.Core/
COPY src/KasiStreetFootball.Infrastructure/KasiStreetFootball.Infrastructure.csproj src/KasiStreetFootball.Infrastructure/
COPY src/KasiStreetFootball.Api/KasiStreetFootball.Api.csproj src/KasiStreetFootball.Api/
RUN dotnet restore src/KasiStreetFootball.Api/KasiStreetFootball.Api.csproj
COPY src/ src/
RUN dotnet publish src/KasiStreetFootball.Api/KasiStreetFootball.Api.csproj \
    --configuration Release --no-restore --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "KasiStreetFootball.Api.dll"]
