# ── Build Stage ───────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files first for Docker layer caching on restore
COPY Hirable.Core/Hirable.Core.csproj Hirable.Core/
COPY Hirable.Application/Hirable.Application.csproj Hirable.Application/
COPY Hirable.EF/Hirable.EF.csproj Hirable.EF/
COPY Hirable.Infrastructure/Hirable.Infrastructure.csproj Hirable.Infrastructure/
COPY Hirable/Hirable.csproj Hirable/

RUN dotnet restore Hirable/Hirable.csproj

# Copy full source and publish Release artifacts
COPY Hirable.Core/ Hirable.Core/
COPY Hirable.Application/ Hirable.Application/
COPY Hirable.EF/ Hirable.EF/
COPY Hirable.Infrastructure/ Hirable.Infrastructure/
COPY Hirable/ Hirable/

RUN dotnet publish Hirable/Hirable.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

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
