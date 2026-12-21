# syntax=docker/dockerfile:1

# ---------- Build stage ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first: project files change far less often than source code,
# so the restore layer stays cached across source-only edits.
COPY Directory.Build.props Directory.Packages.props ./
COPY src/TodoService.Domain/TodoService.Domain.csproj src/TodoService.Domain/
COPY src/TodoService.Application/TodoService.Application.csproj src/TodoService.Application/
COPY src/TodoService.Infrastructure/TodoService.Infrastructure.csproj src/TodoService.Infrastructure/
COPY src/TodoService.Api/TodoService.Api.csproj src/TodoService.Api/
RUN dotnet restore src/TodoService.Api/TodoService.Api.csproj

# Copy the remaining source and publish.
COPY src/ src/
RUN dotnet publish src/TodoService.Api/TodoService.Api.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

# ---------- Runtime stage ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# curl is used by the HEALTHCHECK below (the aspnet image ships without one).
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish ./

# The dotnet images ship a non-root user 'app' (uid 1654); run as it.
USER app

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# Liveness probe (no dependencies). Start period covers container cold start.
HEALTHCHECK --interval=15s --timeout=5s --start-period=20s --retries=5 \
    CMD curl -fsS http://localhost:8080/health/live || exit 1

# SIGTERM is handled by the .NET generic host (graceful shutdown, in-flight
# requests drained up to the host shutdown timeout).
ENTRYPOINT ["dotnet", "TodoService.Api.dll"]