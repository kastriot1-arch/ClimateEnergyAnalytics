# API image (default target) and one-shot migrations image (target: migrations).

FROM mcr.microsoft.com/dotnet/sdk:10.0.405-noble AS build
WORKDIR /src
COPY ClimateEnergy.Api/ClimateEnergy.Api.csproj ClimateEnergy.Api/
RUN dotnet restore ClimateEnergy.Api/ClimateEnergy.Api.csproj
COPY ClimateEnergy.Api/ ClimateEnergy.Api/
RUN dotnet publish ClimateEnergy.Api/ClimateEnergy.Api.csproj -c Release -o /out --no-restore

FROM build AS bundle
# dotnet-ef must match the Microsoft.EntityFrameworkCore version in the csproj.
RUN dotnet tool install dotnet-ef --tool-path /tools --version 10.0.14 \
 && /tools/dotnet-ef migrations bundle --project ClimateEnergy.Api --configuration Release -o /bundle/efbundle

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16-noble AS migrations
WORKDIR /app
COPY --from=bundle /bundle/efbundle .
USER $APP_UID
ENTRYPOINT ["./efbundle"]

# Last stage, so a plain `docker build .` produces the API.
FROM mcr.microsoft.com/dotnet/aspnet:10.0.16-noble AS api
WORKDIR /app
COPY --from=build /out .
# The energy sync writes CSV snapshots here.
RUN mkdir -p exports && chown "$APP_UID" exports
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "ClimateEnergy.Api.dll"]
