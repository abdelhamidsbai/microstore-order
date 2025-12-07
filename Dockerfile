# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project files
COPY ["MicroStore.Order.Domain/MicroStore.Order.Domain.csproj", "MicroStore.Order.Domain/"]
COPY ["MicroStore.Order.Infrastructure/MicroStore.Order.Infrastructure.csproj", "MicroStore.Order.Infrastructure/"]
COPY ["MicroStore.Order.Api/MicroStore.Order.Api.csproj", "MicroStore.Order.Api/"]

# Restore dependencies
RUN dotnet restore "MicroStore.Order.Api/MicroStore.Order.Api.csproj"

# Copy remaining source code
COPY . .

# Build the application
RUN dotnet build "MicroStore.Order.Api/MicroStore.Order.Api.csproj" -c Release -o /app/build

# Publish the application
FROM build AS publish
RUN dotnet publish "MicroStore.Order.Api/MicroStore.Order.Api.csproj" -c Release -o /app/publish

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Copy published files
COPY --from=publish /app/publish .

# Expose port
EXPOSE 8080
EXPOSE 8443

# Set environment variables
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

# Create data directory for SQLite
RUN mkdir -p /data

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=40s --retries=3 \
    CMD curl -f http://localhost:8080/api/orders || exit 1

# Run the application
ENTRYPOINT ["dotnet", "MicroStore.Order.Api.dll"]
