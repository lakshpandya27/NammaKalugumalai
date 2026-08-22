# Base runtime image with Node.js and .NET 8 ASP.NET runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
USER root

# Install Node.js and npm for the Baileys WhatsApp bot
RUN apt-get update && \
    apt-get install -y curl gnupg && \
    curl -fsSL https://deb.nodesource.com/setup_20.x | bash - && \
    apt-get install -y nodejs && \
    rm -rf /var/lib/apt/lists/*

WORKDIR /app
EXPOSE 8080

# Build stage for .NET projects
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY ["NammaKalugumalai.Api/NammaKalugumalai.Api.csproj", "NammaKalugumalai.Api/"]
COPY ["NammaKalugumalai.Shared/NammaKalugumalai.Shared.csproj", "NammaKalugumalai.Shared/"]
RUN dotnet restore "./NammaKalugumalai.Api/NammaKalugumalai.Api.csproj"

COPY . .
WORKDIR "/src/NammaKalugumalai.Api"
RUN dotnet build "./NammaKalugumalai.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

# Publish stage
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./NammaKalugumalai.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# Final production stage
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Copy WhatsAppBot files and pre-authenticated Baileys session
COPY ["WhatsAppBot/", "/app/WhatsAppBot/"]
WORKDIR /app/WhatsAppBot
RUN npm ci --omit=dev || npm install --omit=dev

WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
ENV DOTNET_USE_POLLING_FILE_WATCHER=true
ENV DOTNET_HOSTBUILDER__RELOADCONFIGONCHANGE=false

ENTRYPOINT ["dotnet", "NammaKalugumalai.Api.dll"]