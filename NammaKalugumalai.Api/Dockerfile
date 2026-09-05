# Base runtime: .NET 8 ASP.NET + Node.js 20 for Baileys
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

# Install Node.js & NPM into the runtime image
USER root
RUN apt-get update && apt-get install -y curl \
    && curl -fsSL https://deb.nodesource.com/setup_20.x | bash - \
    && apt-get install -y nodejs \
    && rm -rf /var/lib/apt/lists/*

# Build stage for .NET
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

# Copy .NET compiled binaries
COPY --from=publish /app/publish .

# Copy WhatsAppBot files and install node modules
COPY WhatsAppBot ./WhatsAppBot
WORKDIR /app/WhatsAppBot
RUN npm install --omit=dev

WORKDIR /app
ENTRYPOINT ["dotnet", "NammaKalugumalai.Api.dll"]