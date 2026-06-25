# Local Development with Docker Compose

This guide covers rapid local development using Docker Compose on your laptop.

## Overview

**Environment**: `dev_*` branches  
**Technology**: Docker Compose (no Kubernetes)  
**IDE**: JetBrains Rider with Docker integration  
**Purpose**: Fast iterative development with debugger support  

## Quick Start

### Prerequisites

- Docker Desktop installed and running
- JetBrains Rider installed
- .NET 10.0 SDK installed locally
- Node.js 20+ and npm installed locally

### Starting the Stack

```bash
# From repository root
docker-compose up -d

# View logs
docker-compose logs -f

# Stop the stack
docker-compose down
```

## Docker Compose Architecture

```yaml
version: '3.8'

services:
  # Backend API
  backend:
    build:
      context: ./backend
      dockerfile: Dockerfile
    ports:
      - "5000:8080"      # HTTP
      - "5001:8443"      # HTTPS (self-signed)
    environment:
      - ASPNETCORE_ENVIRONMENT=Development
      - ASPNETCORE_URLS=https://+:8443;http://+:8080
      - ASPNETCORE_Kestrel__Certificates__Default__Path=/app/certs/dev.pfx
      - ASPNETCORE_Kestrel__Certificates__Default__Password=devpassword
    volumes:
      - ./backend/backend:/app/src
      - ${HOME}/.dotnet/user-secrets:/root/.microsoft/usersecrets
    networks:
      - app-network
    healthcheck:
      test: ["CMD", "curl", "-f", "http://localhost:8080/health"]
      interval: 10s
      timeout: 5s
      retries: 3

  # Frontend Web App
  frontend:
    build:
      context: ./frontend
      dockerfile: Dockerfile
      target: development
    ports:
      - "4200:4200"
    environment:
      - NODE_ENV=development
      - ANGULAR_CLI_ANALYTICS=false
    volumes:
      - ./frontend/src:/app/src
      - ./frontend/angular.json:/app/angular.json
      - ./frontend/package.json:/app/package.json
      - ./frontend/tsconfig.json:/app/tsconfig.json
    networks:
      - app-network
    depends_on:
      backend:
        condition: service_healthy
    command: npm start

networks:
  app-network:
    driver: bridge
```

## Rider Configuration for Docker Integration

### Debugging Backend

1. **Open Rider** → Go to `Run` → `Edit Configurations`
2. **Add Configuration** → Select `.NET Core`
3. **Configure**:
   - Name: `Docker Backend Debug`
   - Project: `backend/backend/backend.csproj`
   - Executable: `/usr/bin/dotnet`
   - Program arguments: `run --project /app/src/backend.csproj`
   - Environment: `ASPNETCORE_ENVIRONMENT=Development;ASPNETCORE_URLS=http://+:8080`
   - Docker: Enable and set image to `sample-auto-ci-cd-app-cs-angular-backend:latest`

### Debugging Frontend

1. **Install Angular Language Service extension** in Rider
2. **Run** → `npm start` from terminal or Rider's npm panel
3. **Navigate** to `http://localhost:4200` in browser
4. **DevTools** will attach automatically

## Environment Variables

Create a `.env` file in the root directory:

```env
# Backend
ASPNETCORE_ENVIRONMENT=Development
BACKEND_URL=http://localhost:5000
BACKEND_HTTPS_URL=https://localhost:5001

# Frontend
ANGULAR_CLI_ANALYTICS=false
API_BASE_URL=http://localhost:5000

# Docker
DOCKER_BUILDKIT=1
COMPOSE_DOCKER_CLI_BUILD=1
```

## Common Development Tasks

### Rebuild Backend Image

```bash
docker-compose build backend
docker-compose up -d backend
```

### Rebuild Frontend Image

```bash
docker-compose build frontend
docker-compose up -d frontend
```

### View Real-Time Logs

```bash
# All services
docker-compose logs -f

# Specific service
docker-compose logs -f backend
docker-compose logs -f frontend
```

### Access Container Shell

```bash
# Backend
docker-compose exec backend bash

# Frontend
docker-compose exec frontend bash
```

### Clean Build (Remove Images & Volumes)

```bash
docker-compose down -v
docker-compose build --no-cache
docker-compose up -d
```

## Network Communication

- **Backend URL from Frontend**: `http://backend:8080` (internal to Docker network)
- **Frontend URL from Browser**: `http://localhost:4200`
- **Backend URL from Browser**: `http://localhost:5000`

## Health Checks

The backend includes a health check endpoint:

```bash
# From host
curl http://localhost:5000/health

# From frontend container
curl http://backend:8080/health
```

## Debugging Tips

### Break Points in Rider

1. Set breakpoints in `backend/Program.cs` or any other C# file
2. Run with debug configuration
3. Request an endpoint from frontend
4. Rider will pause at breakpoints

### Hot Reload

- **Backend**: Rider can hot-reload changes (if using `dotnet watch`)
- **Frontend**: Angular CLI automatically recompiles on file changes

### View Network Activity

```bash
# Inspect network calls from frontend container
docker-compose exec frontend curl -v http://backend:8080/api/items
```

## Next Steps

- See [03-ORACLE-CLOUD-SETUP.md](./03-ORACLE-CLOUD-SETUP.md) for production deployment
- See [04-MINIKUBE-INTEGRATION.md](./04-MINIKUBE-INTEGRATION.md) for local K8s testing
