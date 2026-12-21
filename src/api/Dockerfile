# API image. Build from the repo root so Directory.Build.props /
# Directory.Packages.props / global.json apply:
#   docker build -f src/api/Dockerfile -t wiseclothes-api .
# Runtime configuration comes from env vars (ConnectionStrings__Default,
# Jwt__SigningKey, Storage__*, Stripe__*); the dev defaults keep it bootable
# against the compose Postgres without secrets baked into the image.
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /repo

COPY src/api/global.json src/api/Directory.Build.props src/api/Directory.Packages.props src/api/.editorconfig src/api/
COPY src/api/src/WiseClothes.Domain/WiseClothes.Domain.csproj src/api/src/WiseClothes.Domain/
COPY src/api/src/WiseClothes.Application/WiseClothes.Application.csproj src/api/src/WiseClothes.Application/
COPY src/api/src/WiseClothes.Infrastructure/WiseClothes.Infrastructure.csproj src/api/src/WiseClothes.Infrastructure/
COPY src/api/src/WiseClothes.Api/WiseClothes.Api.csproj src/api/src/WiseClothes.Api/
RUN dotnet restore src/api/src/WiseClothes.Api/WiseClothes.Api.csproj

COPY src/api/src/ src/api/src/
RUN dotnet publish src/api/src/WiseClothes.Api/WiseClothes.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "WiseClothes.Api.dll"]
