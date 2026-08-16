# Base runtime with .NET 8 and Node.js
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
RUN apt-get update && apt-get install -y curl gnupg \
    && curl -fsSL https://deb.nodesource.com/setup_20.x | bash - \
    && apt-get install -y nodejs \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV DOTNET_USE_POLLING_FILE_WATCHER=true
ENV DOTNET_HOSTBUILDER__RELOADCONFIGONCHANGE=false

# Build Stage for .NET API
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["NammaKalugumalai.Api/NammaKalugumalai.Api.csproj", "NammaKalugumalai.Api/"]
RUN dotnet restore "NammaKalugumalai.Api/NammaKalugumalai.Api.csproj"
COPY . .
WORKDIR "/src/NammaKalugumalai.Api"
RUN dotnet build "NammaKalugumalai.Api.csproj" -c Release -o /app/build

# Publish Stage
FROM build AS publish
RUN dotnet publish "NammaKalugumalai.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Final Image
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Copy WhatsAppBot directory
COPY WhatsAppBot /app/WhatsAppBot
WORKDIR /app/WhatsAppBot
RUN npm install --omit=dev

WORKDIR /app
ENTRYPOINT ["dotnet", "NammaKalugumalai.Api.dll"]