#!/bin/bash

# Docker build script for ARM64 Linux
# This script builds the Contact API for ARM64 architecture

set -e

echo "🐳 Building Contact API for ARM64 Linux..."

# Get version from git or use default
VERSION=${1:-$(git describe --tags --always 2>/dev/null || echo "latest")}
IMAGE_NAME="contact-api"
FULL_IMAGE_NAME="${IMAGE_NAME}:${VERSION}"

echo "📦 Building image: ${FULL_IMAGE_NAME}"

# Build for ARM64
docker build \
    --platform linux/arm64 \
    --tag "${FULL_IMAGE_NAME}" \
    --tag "${IMAGE_NAME}:latest" \
    --build-arg VERSION="${VERSION}" \
    .

echo "✅ Build completed successfully!"
echo "🚀 Image ready: ${FULL_IMAGE_NAME}"

# Optional: Show image size
echo "📊 Image size:"
docker images "${IMAGE_NAME}" --format "table {{.Repository}}\t{{.Tag}}\t{{.Size}}"

echo ""
echo "💡 To run the container:"
echo "   # Production (dengan password):"
echo "   docker-compose up -d"
echo "   # Simple (untuk testing):"
echo "   docker-compose -f docker-compose.simple.yml up -d"
echo "   API will be available at: http://localhost:8080"
echo ""
echo "🔧 To run development environment:"
echo "   docker-compose -f docker-compose.dev.yml up -d"
echo "   Then run: dotnet run (API will use localhost:5433 and localhost:6380)"