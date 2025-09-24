# Use multi-platform .NET SDK for build stage
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:8.0 AS build-env

# Set working directory
WORKDIR /app

# Copy project file and restore dependencies
COPY *.csproj ./
RUN dotnet restore --arch arm64

# Copy everything else and build
COPY . ./
RUN dotnet publish -c Release -o out --arch arm64 --os linux

# Build runtime image for ARM64
FROM --platform=linux/arm64 mcr.microsoft.com/dotnet/aspnet:8.0

# Install necessary packages for PostgreSQL and Redis connectivity
RUN apt-get update && apt-get install -y \
    curl \
    && rm -rf /var/lib/apt/lists/*

# Create non-root user for security
RUN useradd -m -s /bin/bash appuser

WORKDIR /app

# Copy published files from build stage
COPY --from=build-env /app/out .

# Change ownership to app user
RUN chown -R appuser:appuser /app

# Switch to non-root user
USER appuser

# Expose port
EXPOSE 8080

# Set environment variables
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

# Health check
HEALTHCHECK --interval=30s --timeout=3s --start-period=10s --retries=3 \
  CMD curl -f http://localhost:8080/health || exit 1

# Run the application
ENTRYPOINT ["dotnet", "contact.dll"]