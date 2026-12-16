# One image for the whole app: the API serves the built React app from wwwroot.

FROM node:20-alpine AS web
WORKDIR /web
COPY web/package.json web/package-lock.json ./
RUN npm ci
COPY web/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /src
# Project files first, so the restore layer is cached until a dependency changes.
COPY src/DistroFlow.Domain/DistroFlow.Domain.csproj src/DistroFlow.Domain/
COPY src/DistroFlow.Application/DistroFlow.Application.csproj src/DistroFlow.Application/
COPY src/DistroFlow.Infrastructure/DistroFlow.Infrastructure.csproj src/DistroFlow.Infrastructure/
COPY src/DistroFlow.Api/DistroFlow.Api.csproj src/DistroFlow.Api/
RUN dotnet restore src/DistroFlow.Api/DistroFlow.Api.csproj
COPY src/ src/
RUN dotnet publish src/DistroFlow.Api/DistroFlow.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=api /app ./
COPY --from=web /web/dist ./wwwroot

# Uploaded images; mount a volume here so they survive a new container.
RUN mkdir -p storage/media && chown -R $APP_UID storage

ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_FORWARDEDHEADERS_ENABLED=true
EXPOSE 8080

# The non-root user that the .NET images provide.
USER $APP_UID
ENTRYPOINT ["dotnet", "DistroFlow.Api.dll"]
