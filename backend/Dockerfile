# --- Сборка фронтенда ---
FROM node:22-alpine AS frontend
WORKDIR /src/frontend

COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci

COPY frontend/ ./
RUN npm run build

# --- Сборка монолита ---
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY backend/VkClone.csproj backend/
RUN dotnet restore backend/VkClone.csproj

COPY backend/ backend/
RUN dotnet publish backend/VkClone.csproj --no-restore \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

# --- Runtime: один процесс отдаёт и API, и статику ---
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .
COPY --from=frontend /src/frontend/dist ./wwwroot

# Render передаёт свой PORT (по умолчанию 10000), локально используем 8080.
ENV PORT=8080
EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=5s --start-period=30s --retries=3 \
    CMD sh -c 'curl -fsS "http://localhost:${PORT:-8080}/health" || exit 1'

ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://+:${PORT:-8080} exec dotnet VkClone.dll"]
