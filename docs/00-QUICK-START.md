# Quick Start Guide

This guide will get you started with the hybrid CI/CD architecture in 5 minutes.

## Prerequisites

- Docker Desktop (with Docker Compose)
- .NET 10.0 SDK
- Node.js 20+
- kubectl
- Minikube (for integration testing)
- JetBrains Rider (optional, for backend development)

## Step 1: Clone and Install (2 min)

```bash
# Clone repository
git clone https://github.com/YOUR_ORG/sample-auto-ci-cd-app-cs-angular.git
cd sample-auto-ci-cd-app-cs-angular

# Install backend dependencies (if needed)
cd backend/backend && dotnet restore
cd ../..

# Install frontend dependencies
cd frontend && npm install
cd ..
```

## Step 2: Local Development with Docker Compose (3 min)

```bash
# Start the entire stack
docker-compose up -d

# Wait for services to be healthy (about 30 seconds)
docker-compose ps

# Test the API
curl http://localhost:5000/api/items

# Access the frontend
open http://localhost:4200
```

**That's it!** Your application is running locally.

### Common Commands

```bash
# View logs
docker-compose logs -f

# Stop everything
docker-compose down

# Rebuild after code changes
docker-compose build
docker-compose up -d
```

## Step 3: Develop in JetBrains Rider (Backend)

1. Open `/backend` folder in Rider
2. Trust the project when prompted
3. Rider should auto-detect the `.NET 10.0` SDK
4. To debug:
   - Edit > Run > Edit Configurations
   - Create new `.NET Core` run configuration
   - Set breakpoints and run with `Shift+F9`

## Step 4: Develop in Your IDE (Frontend)

```bash
# Angular dev server (auto-reload)
cd frontend
npm start

# Open http://localhost:4200
# Changes auto-reload in browser
```

## Step 5: Test with Minikube (Integration Testing)

```bash
# Start Minikube
minikube start --driver=docker

# Create dev namespace
kubectl create namespace dev

# Build images for Minikube
eval $(minikube docker-env)
docker build -t backend:latest ./backend
docker build -t frontend:latest ./frontend

# Deploy to Minikube
kubectl apply -f infrastructure/minikube/

# Access your app
open http://$(minikube ip)
```

## Step 6: Deploy to Oracle Cloud (Production)

Follow **[03-ORACLE-CLOUD-SETUP.md](docs/03-ORACLE-CLOUD-SETUP.md)** for:
1. Creating Oracle Cloud VM
2. Installing K3s
3. Setting up Argo CD
4. Configuring your domain

**Quick version** (if you already have Oracle VM):

```bash
# SSH to Oracle VM
ssh -i oci_key.pem ubuntu@<PUBLIC_IP>

# Install K3s
curl -sfL https://get.k3s.io | sh -s - server --disable servicelb

# Copy kubeconfig locally
scp -i oci_key.pem ubuntu@<PUBLIC_IP>:/etc/rancher/k3s/k3s.yaml ~/.kube/config-oracle

# Deploy (via Git)
git push origin main
# Argo CD auto-deploys from main branch
```

## Step 7: Deploy via Git

The complete CI/CD flow:

1. **Local feature branch**: Work locally with `dev_*` branch
2. **Test branch**: Push to `dev` branch → Minikube integration tests
3. **Production**: Merge to `main` branch → Automatic Oracle K3s deployment

```bash
# Feature development
git checkout -b feature/my-feature dev
# Make changes, test locally with docker-compose
git add .
git commit -m "Add feature"

# Integration testing on Minikube
git push origin feature/my-feature
# Create PR to dev
# After review, merge to dev
# GitHub Actions Self-Hosted Runner tests on Minikube

# Production deployment
# Merge dev → main
git checkout main
git merge develop
git push origin main
# GitHub Actions builds & pushes to GHCR
# Argo CD auto-syncs Oracle K3s
# Your app goes live!
```

## API Endpoints

Test the backend API:

```bash
# Get all items
curl http://localhost:5000/api/items

# Create item
curl -X POST http://localhost:5000/api/items \
  -H "Content-Type: application/json" \
  -d '{"name":"My Item","description":"Test item","status":"Active"}'

# Get specific item
curl http://localhost:5000/api/items/1

# Update item
curl -X PUT http://localhost:5000/api/items/1 \
  -H "Content-Type: application/json" \
  -d '{"name":"Updated Name"}'

# Delete item
curl -X DELETE http://localhost:5000/api/items/1

# Health checks
curl http://localhost:5000/health
curl http://localhost:5000/health/live
curl http://localhost:5000/health/ready
```

## Troubleshooting

### Backend won't start

```bash
# Check if port 5000 is already in use
lsof -i :5000

# Kill the process
kill -9 <PID>

# Try again
docker-compose restart backend
```

### Frontend won't connect to backend

```bash
# Frontend container can reach backend via hostname "backend"
# From frontend container:
docker-compose exec frontend curl http://backend:8080

# Browser might have CORS issues - backend has CORS enabled
# Check backend logs:
docker-compose logs backend | grep -i cors
```

### Minikube IP issues

```bash
# Get Minikube IP
minikube ip

# Add to /etc/hosts
echo "$(minikube ip) app.local" | sudo tee -a /etc/hosts

# Test
curl http://app.local
```

## Next Steps

1. **Read the full docs**: See `docs/` folder for detailed guides
2. **Setup Oracle Cloud**: Follow `docs/03-ORACLE-CLOUD-SETUP.md`
3. **Configure GitHub Actions**: Update `.github/workflows/` with your repo name
4. **Add your domain**: Update all `yourdomain.com` references

## Environment Overview

| Environment | Branch | Trigger | Technology | Status Check |
|-------------|--------|---------|-----------|-------------|
| **Local Dev** | `dev_*` | Manual | Docker Compose | `docker-compose ps` |
| **Integration** | `dev` | Push | Minikube + K8s | `kubectl get pods -n dev` |
| **Production** | `main` | Push | Oracle K3s + Argo CD | `kubectl get pods` |

## File Locations Quick Reference

```
📁 Backend
  └─ backend/backend/Program.cs ← Edit API endpoints here

📁 Frontend  
  └─ frontend/src/app/app.ts ← Edit UI components here

📁 Docker
  └─ docker-compose.yml ← Local dev configuration

📁 Kubernetes
  ├─ infrastructure/k3s/ ← Production manifests
  ├─ infrastructure/minikube/ ← Local K8s manifests
  └─ infrastructure/argo-cd/ ← GitOps applications

📁 CI/CD
  └─ .github/workflows/ ← GitHub Actions pipelines

📁 Documentation
  └─ docs/ ← Comprehensive guides
```

## Key Ports

- **5000**: Backend API (HTTP)
- **5001**: Backend API (HTTPS local)
- **4200**: Frontend dev server
- **80/443**: Frontend production (via Nginx/Traefik)
- **8080**: Kubernetes API server
- **6443**: K3s API

## Performance Tips

### Docker Compose
- Use `docker-compose build --no-cache` to force rebuild
- Use volume mounts for hot-reload development
- Check `docker system prune` to free up space

### Minikube
- Allocate sufficient CPU/RAM: `--cpus=4 --memory=8192`
- Use Docker driver (not VirtualBox): `--driver=docker`
- Use `eval $(minikube docker-env)` for local image builds

### Kubernetes
- Monitor resource usage: `kubectl top pods`
- Check pod events: `kubectl describe pod <POD_NAME>`
- View logs: `kubectl logs -f deployment/<APP>`

---

✅ You're now ready to develop, test, and deploy! 🚀
