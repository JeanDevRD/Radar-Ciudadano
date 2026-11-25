# ── 1. Base runtime ──────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_HTTP_PORTS=8080

# ── 2. Build stage ────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copiar archivos de proyecto y restaurar dependencias
COPY ["RadarCiudadano.WebApp/RadarCiudadano.WebApp.csproj", "RadarCiudadano.WebApp/"]
COPY ["RadarCiudadano.Core.Application/RadarCiudadano.Core.Application.csproj", "RadarCiudadano.Core.Application/"]
COPY ["RadarCiudadano.Core.Domain/RadarCiudadano.Core.Domain.csproj", "RadarCiudadano.Core.Domain/"]
COPY ["RadarCiudadano.Infraestructure.Persistence/RadarCiudadano.Infraestructure.Persistence.csproj", "RadarCiudadano.Infraestructure.Persistence/"]
COPY ["RadarCiudadano.Infrastructure.Shared/RadarCiudadano.Infrastructure.Shared.csproj", "RadarCiudadano.Infrastructure.Shared/"]
COPY ["RadareCiudadano.Infraestructure.Identity/RadareCiudadano.Infraestructure.Identity.csproj", "RadareCiudadano.Infraestructure.Identity/"]

RUN dotnet restore "RadarCiudadano.WebApp/RadarCiudadano.WebApp.csproj"

# Copiar el resto del código y publicar
COPY . .
WORKDIR "/src/RadarCiudadano.WebApp"
RUN dotnet publish "RadarCiudadano.WebApp.csproj" -c Release -o /app/publish /p:UseAppHost=false

# ── 3. Final runtime image ────────────────────────────────────────────────────
FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "RadarCiudadano.WebApp.dll"]
