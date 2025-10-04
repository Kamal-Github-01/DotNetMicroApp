#!/bin/bash

# Event-Driven E-Commerce Microservices Development Setup Script
# This script sets up the development environment for the e-commerce microservices

set -e

echo "🚀 Setting up Event-Driven E-Commerce Microservices Development Environment"
echo "============================================================================"

# Check prerequisites
echo "📋 Checking prerequisites..."

# Check Docker
if ! command -v docker &> /dev/null; then
    echo "❌ Docker is not installed. Please install Docker and try again."
    exit 1
fi

# Check Docker Compose
if ! command -v docker-compose &> /dev/null; then
    echo "❌ Docker Compose is not installed. Please install Docker Compose and try again."
    exit 1
fi

# Check Node.js
if ! command -v node &> /dev/null; then
    echo "⚠️ Node.js is not installed. Some features may not work properly."
    echo "   Please install Node.js from https://nodejs.org/"
fi

# Check .NET SDK
if ! command -v dotnet &> /dev/null; then
    echo "⚠️ .NET SDK is not installed. Building services locally won't work."
    echo "   Please install .NET 8 SDK from https://dotnet.microsoft.com/download"
fi

echo "✅ Prerequisites check completed"

# Create necessary directories
echo "📁 Creating project directories..."
mkdir -p logs
mkdir -p data/databases
mkdir -p data/uploads
mkdir -p monitoring/prometheus
mkdir -p monitoring/grafana

# Set up environment files
echo "🔧 Setting up environment configuration..."

# Create .env file for Docker Compose
cat > .env << EOF
# Environment Configuration for E-Commerce Microservices

# Application Environment
ASPNETCORE_ENVIRONMENT=Development
NODE_ENV=development

# Service Ports
AUTH_SERVICE_PORT=5000
PRODUCT_CATALOG_PORT=5001
ORDER_SERVICE_PORT=5002
INVENTORY_SERVICE_PORT=5003
PAYMENT_SERVICE_PORT=5004
NOTIFICATION_SERVICE_PORT=5005
SHIPPING_SERVICE_PORT=5006
REACT_FRONTEND_PORT=3000

# JWT Configuration
JWT_SECRET_KEY=SuperSecretKey123456789012345678901234567890
JWT_ISSUER=ecommerce-microservices
JWT_AUDIENCE=ecommerce-users
JWT_EXPIRY_MINUTES=60

# Database Configuration (Development)
DATABASE_PROVIDER=InMemory

# Azure Service Bus (Development - use emulator or test instance)
SERVICE_BUS_CONNECTION_STRING=Endpoint=sb://localhost;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=fake-key-for-development

# CORS Configuration
CORS_ALLOWED_ORIGINS=http://localhost:3000,http://localhost:3001

# Logging
LOG_LEVEL=Information
SERILOG_MINIMUM_LEVEL=Information

# Feature Flags
ENABLE_SWAGGER=true
ENABLE_DETAILED_ERRORS=true
ENABLE_METRICS=true

# Performance
MAX_CONCURRENT_REQUESTS=100
REQUEST_TIMEOUT_SECONDS=30
EOF

# Set up appsettings.Development.json for services
echo "📄 Creating development configuration files..."

# Create development configuration for services
for service in AuthServer ProductCatalogService ServiceA ServiceB; do
    if [ -d "src/$service" ]; then
        cat > "src/$service/appsettings.Development.json" << EOF
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore": "Information"
    }
  },
  "ConnectionStrings": {
    "DefaultConnection": "InMemory",
    "ServiceBus": "Endpoint=sb://localhost;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=fake-key-for-development"
  },
  "JWT": {
    "SecretKey": "SuperSecretKey123456789012345678901234567890",
    "Issuer": "ecommerce-microservices",
    "Audience": "ecommerce-users",
    "ExpiryMinutes": 60
  },
  "CORS": {
    "AllowedOrigins": ["http://localhost:3000", "http://localhost:3001"]
  },
  "HealthChecks": {
    "Enabled": true,
    "TimeoutSeconds": 30
  }
}
EOF
        echo "✅ Created appsettings.Development.json for $service"
    fi
done

# Install React dependencies
if [ -d "react-app" ] && command -v npm &> /dev/null; then
    echo "📦 Installing React application dependencies..."
    cd react-app
    npm install
    cd ..
    echo "✅ React dependencies installed"
fi

# Build and start services
echo "🔨 Building and starting services..."
docker-compose build
docker-compose up -d

# Wait for services to be healthy
echo "⏳ Waiting for services to be healthy..."
sleep 30

# Check service health
echo "🏥 Checking service health..."

services=("authserver:5000" "product-catalog-service:5001" "serviceb:5002")
all_healthy=true

for service in "${services[@]}"; do
    service_name=$(echo $service | cut -d: -f1)
    port=$(echo $service | cut -d: -f2)
    
    if curl -f -s "http://localhost:$port/health" > /dev/null 2>&1; then
        echo "✅ $service_name is healthy"
    else
        echo "❌ $service_name is not responding on port $port"
        all_healthy=false
    fi
done

# Display service URLs
echo ""
echo "🌐 Service URLs:"
echo "==============="
echo "🔐 Authentication Service: http://localhost:5000"
echo "   - Swagger UI: http://localhost:5000/swagger"
echo "   - Health: http://localhost:5000/health"
echo ""
echo "📦 Product Catalog Service: http://localhost:5001"
echo "   - Swagger UI: http://localhost:5001/swagger"
echo "   - Health: http://localhost:5001/health"
echo ""
echo "📋 Order Service: http://localhost:5002"
echo "   - Swagger UI: http://localhost:5002/swagger"
echo "   - Health: http://localhost:5002/health"
echo ""
echo "🌍 React Frontend: http://localhost:3000"
echo ""

# Display quick test commands
echo "🧪 Quick Test Commands:"
echo "======================"
echo ""
echo "# Test Authentication:"
echo 'curl -X POST http://localhost:5000/api/auth/login \'
echo '  -H "Content-Type: application/json" \'
echo '  -d '"'"'{"username": "admin", "password": "password"}'"'"
echo ""
echo "# Test Product Catalog (public):"
echo 'curl http://localhost:5001/api/product'
echo ""
echo "# Test Product Categories:"
echo 'curl http://localhost:5001/api/product/categories'
echo ""

if $all_healthy; then
    echo "🎉 Development environment is ready!"
    echo ""
    echo "💡 Next Steps:"
    echo "- Open http://localhost:3000 to access the React frontend"
    echo "- Use the test commands above to verify API functionality"
    echo "- Check logs with: docker-compose logs -f [service-name]"
    echo "- Stop services with: docker-compose down"
else
    echo "⚠️ Some services are not healthy. Check the logs:"
    echo "docker-compose logs"
fi

echo ""
echo "📚 Documentation:"
echo "- Architecture: docs/architecture.md"
echo "- API Documentation: Available at each service's /swagger endpoint"
echo "- Kubernetes Deployment: k8s/ directory"
echo ""
echo "Happy coding! 🚀"