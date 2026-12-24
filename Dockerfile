# ── Etapa 1: build ────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore em camada própria (só refaz quando um .csproj muda)
COPY global.json ArkaPro.Business.slnx ./
COPY ArkaPro.Business.Domain/ArkaPro.Business.Domain.csproj ArkaPro.Business.Domain/
COPY ArkaPro.Business.Application/ArkaPro.Business.Application.csproj ArkaPro.Business.Application/
COPY ArkaPro.Business.Infrastructure/ArkaPro.Business.Infrastructure.csproj ArkaPro.Business.Infrastructure/
COPY ArkaPro.Business.Api/ArkaPro.Business.Api.csproj ArkaPro.Business.Api/
RUN dotnet restore ArkaPro.Business.Api/ArkaPro.Business.Api.csproj

COPY . .
RUN dotnet publish ArkaPro.Business.Api/ArkaPro.Business.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ── Etapa 2: runtime ──────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
# A imagem oficial já escuta na 8080 (ASPNETCORE_HTTP_PORTS)
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

COPY --from=build /app/publish .

# Usuário sem privilégios (já existe na imagem oficial)
USER $APP_UID

ENTRYPOINT ["dotnet", "ArkaPro.Business.Api.dll"]
