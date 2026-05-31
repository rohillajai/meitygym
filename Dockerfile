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

# Listen on 8080 (most PaaS platforms route here; override with PORT/ASPNETCORE_URLS if needed)
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "GoIGymMS.dll"]
