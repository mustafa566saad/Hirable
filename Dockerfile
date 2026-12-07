# ── Build Stage ───────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files first for Docker layer caching on restore
COPY src/Hirable.Core/Hirable.Core.csproj src/Hirable.Core/
COPY src/Hirable.Application/Hirable.Application.csproj src/Hirable.Application/
COPY src/Hirable.EF/Hirable.EF.csproj src/Hirable.EF/
COPY src/Hirable.Infrastructure/Hirable.Infrastructure.csproj src/Hirable.Infrastructure/
COPY src/Hirable/Hirable.csproj src/Hirable/

RUN dotnet restore src/Hirable/Hirable.csproj

# Copy full source and publish Release artifacts
COPY src/Hirable.Core/ src/Hirable.Core/
COPY src/Hirable.Application/ src/Hirable.Application/
COPY src/Hirable.EF/ src/Hirable.EF/
COPY src/Hirable.Infrastructure/ src/Hirable.Infrastructure/
COPY src/Hirable/ src/Hirable/

RUN dotnet publish src/Hirable/Hirable.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ── Runtime Stage ─────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

EXPOSE 8080

COPY --from=build /app/publish .

# Run as the built-in non-root app user
USER $APP_UID

ENTRYPOINT ["dotnet", "Hirable.dll"]
