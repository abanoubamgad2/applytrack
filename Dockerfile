# Build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy the project files first so `dotnet restore` is cached until a package changes.
COPY src/ApplyTrack.Domain/ApplyTrack.Domain.csproj src/ApplyTrack.Domain/
COPY src/ApplyTrack.Infrastructure/ApplyTrack.Infrastructure.csproj src/ApplyTrack.Infrastructure/
COPY src/ApplyTrack.Api/ApplyTrack.Api.csproj src/ApplyTrack.Api/
RUN dotnet restore src/ApplyTrack.Api/ApplyTrack.Api.csproj

COPY . .
RUN dotnet publish src/ApplyTrack.Api/ApplyTrack.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "ApplyTrack.Api.dll"]
