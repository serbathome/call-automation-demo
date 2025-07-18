# Use the official .NET 8.0 runtime as base image
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

# Use the official .NET 8.0 SDK for building
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["service.csproj", "."]
RUN dotnet restore "./service.csproj"
COPY . .
WORKDIR "/src/."
RUN dotnet build "service.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "service.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
# Copy wwwroot directly from source
COPY wwwroot ./wwwroot
ENTRYPOINT ["dotnet", "service.dll"]