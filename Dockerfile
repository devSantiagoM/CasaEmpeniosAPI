# syntax=docker/dockerfile:1

# ---- build ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/ src/

RUN dotnet restore src/CasaEmpenos.Api/CasaEmpenos.Api.csproj
RUN dotnet publish src/CasaEmpenos.Api/CasaEmpenos.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app

# ---- runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_RUNNING_IN_CONTAINER=true
EXPOSE 8080

COPY --from=build /app .

# Usuario sin privilegios que ya trae la imagen oficial
USER $APP_UID

ENTRYPOINT ["dotnet", "CasaEmpenos.Api.dll"]
