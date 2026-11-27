# ---- Build stage ----
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# Restore first (cached unless the project files change).
COPY src/ClientPortal.Api/ClientPortal.Api.csproj src/ClientPortal.Api/
COPY src/ClientPortal.Application/ClientPortal.Application.csproj src/ClientPortal.Application/
COPY src/ClientPortal.Domain/ClientPortal.Domain.csproj src/ClientPortal.Domain/
COPY src/ClientPortal.Infrastructure/ClientPortal.Infrastructure.csproj src/ClientPortal.Infrastructure/
RUN dotnet restore src/ClientPortal.Api/ClientPortal.Api.csproj

# Copy the rest and publish.
COPY src/ src/
RUN dotnet publish src/ClientPortal.Api/ClientPortal.Api.csproj -c Release -o /app

# ---- Runtime stage ----
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
COPY --from=build /app ./

ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

ENTRYPOINT ["dotnet", "ClientPortal.Api.dll"]
