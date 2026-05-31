# syntax=docker/dockerfile:1
# Multi-stage build for the GoI Gym Management System (ASP.NET Core .NET 8)

# ---- Build stage ----
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Restore first (better layer caching)
COPY GoIGymMS.csproj ./
RUN dotnet restore GoIGymMS.csproj

# Copy the rest and publish
COPY . ./
RUN dotnet publish GoIGymMS.csproj -c Release -o /app/publish /p:UseAppHost=false

# ---- Runtime stage ----
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish ./

# Bind to the platform-provided $PORT (Railway/Render inject it); fall back to 8080 locally
EXPOSE 8080
ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://+:${PORT:-8080} dotnet GoIGymMS.dll"]
