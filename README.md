# Hybrid CI/CD Architecture: Local Development + Oracle K3s Production

A complete, production-grade infrastructure for ASP.NET Core + Angular monorepo with hybrid local development and cloud deployment.

## 🏗️ Architecture at a Glance

```
┌─────────────────────────────────────────────────────────────┐
│                    Your Laptop (Local)                       │
│                                                               │
│  dev_* branches → Docker Compose (rapid local dev)          │
│  dev branch     → Minikube (integration testing)            │
└─────────────────────────────────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────┐
│               GitHub Actions Self-Hosted Runner             │
│         (on your laptop, triggered by dev branch)           │
└─────────────────────────────────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────┐
│              main branch → GitHub Actions                    │
│         Build & Push to GHCR (GitHub Container Registry)    │
│         Trigger Argo CD on Oracle Cloud                      │
└─────────────────────────────────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────┐
│         Oracle Cloud Infrastructure (Production)            │
│                                                               │
│  K3s Cluster with:                                          │
│  • Argo CD (GitOps deployments)                             │
│  • Traefik (Ingress + load balancing)                       │
│  • Cert-Manager (Let's Encrypt automatic HTTPS)            │
│  • Backend & Frontend deployments                            │
│  • Health checks & auto-scaling                             │
└─────────────────────────────────────────────────────────────┘
```

## 📁 Repository Structure

```
sample-auto-ci-cd-app-cs-angular/
├── backend/                              # ASP.NET Core 10.0 Minimal API
│   └── backend/
│       ├── Program.cs                   # API endpoints (GET/POST/PUT/DELETE)
│       ├── backend.csproj
│       └── Dockerfile                   # Multi-stage build for production
│
├── frontend/                             # Angular Standalone Components
│   ├── src/
│   │   ├── app/
│   │   │   ├── app.ts                   # Root component
│   │   │   ├── services/
│   │   │   │   └── api.service.ts       # Backend API client
│   │   └── main.ts
│   ├── Dockerfile                       # Build + Nginx reverse proxy
│   ├── nginx.conf
│   └── package.json
│
├── infrastructure/
│   ├── k3s/                             # Production K3s manifests
│   │   ├── 00-namespaces.yaml
│   │   ├── 01-backend.yaml              # Deployment + Service
│   │   ├── 02-frontend.yaml
│   │   └── 03-ingress.yaml              # Traefik + Cert-Manager
│   │
│   ├── argo-cd/                         # GitOps configuration
│   │   ├── backend-application.yaml
│   │   └── frontend-application.yaml
│   │
│   └── minikube/                        # Local K8s for integration tests
│       ├── backend-deployment.yaml
│       ├── frontend-deployment.yaml
│       └── ingress.yaml
│
├── .github/workflows/
│   ├── dev-deploy.yaml                  # dev branch → Minikube
│   ├── prod-deploy.yaml                 # main branch → GHCR + Argo CD
│   └── docker-build-test.yaml           # PR validation
│
├── docker-compose.yml                   # Local rapid development
│
└── docs/
    ├── 01-REPOSITORY-STRUCTURE.md       # This file
    ├── 02-LOCAL-DEVELOPMENT.md          # Docker Compose guide
    ├── 03-ORACLE-CLOUD-SETUP.md         # Oracle Cloud + K3s setup
    ├── 04-MINIKUBE-INTEGRATION.md       # Local K8s testing
    ├── 05-CICD-PIPELINES.md             # GitHub Actions workflows
    └── 06-ARGO-CD-GITOPS.md             # GitOps deployment strategy
```

## 🚀 Quick Start

### 1. Local Development (Docker Compose)

```bash
# Start the full stack
docker-compose up -d

# Access services
curl http://localhost:5000/api/items        # Backend
open http://localhost:4200                  # Frontend
```

**View logs**: `docker-compose logs -f`  
**Stop**: `docker-compose down`

### 2. Local Integration (Minikube)

```bash
# Start Minikube
minikube start --driver=docker --cpus=4 --memory=8192

# Create dev namespace
kubectl create namespace dev

# Build and deploy
eval $(minikube docker-env)
docker build -t backend:latest ./backend
docker build -t frontend:latest ./frontend
kubectl apply -f infrastructure/minikube/

# Access app
open http://$(minikube ip)
```

### 3. Production (Oracle Cloud K3s)

**Prerequisites**: Oracle Always Free Tier account

```bash
# Follow docs/03-ORACLE-CLOUD-SETUP.md to:
# 1. Create ARM VM on Oracle Cloud
# 2. Install K3s
# 3. Install Argo CD
# 4. Configure Let's Encrypt certificates

# Deploy via GitOps
kubectl apply -f infrastructure/argo-cd/
```

## 🔄 Branching Strategy

| Branch | Environment | Trigger | Deployment |
|--------|-------------|---------|------------|
| `dev_*` | Local | Manual | Docker Compose (`docker-compose up`) |
| `dev` | Local | Push | Minikube (Self-Hosted Runner) |
| `main` | Production | Push | Oracle K3s (Argo CD + GitOps) |

## 🛠️ Technology Stack

**Backend**: ASP.NET Core 10.0 (Minimal API)
- Health check endpoints (`/health`, `/health/live`, `/health/ready`)
- CORS enabled for frontend
- In-memory data storage (no database)
- Full CRUD API: GET, POST, PUT, DELETE on `/api/items`

**Frontend**: Angular (Standalone Components)
- HttpClient for backend communication
- Development server on port 4200
- Nginx reverse proxy in production

**Infrastructure**:
- **Local Dev**: Docker + Docker Compose
- **Local Integration**: Minikube (Docker driver)
- **Production**: Oracle Cloud (K3s on ARM VM)
- **Container Registry**: GitHub Container Registry (GHCR)
- **GitOps**: Argo CD
- **Ingress**: Traefik
- **TLS**: Cert-Manager + Let's Encrypt

## 📚 Documentation

- **[02-LOCAL-DEVELOPMENT.md](./docs/02-LOCAL-DEVELOPMENT.md)** - Docker Compose setup with JetBrains Rider integration
- **[03-ORACLE-CLOUD-SETUP.md](./docs/03-ORACLE-CLOUD-SETUP.md)** - Complete Oracle Cloud and K3s configuration
- **[04-MINIKUBE-INTEGRATION.md](./docs/04-MINIKUBE-INTEGRATION.md)** - Local Kubernetes testing
- **[05-CICD-PIPELINES.md](./docs/05-CICD-PIPELINES.md)** - GitHub Actions workflows
- **[06-ARGO-CD-GITOPS.md](./docs/06-ARGO-CD-GITOPS.md)** - GitOps deployment strategy

## ⚙️ Configuration

### Environment Variables

Create `.env` in root:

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
```

### GitHub Secrets

**For production deployments**, add to GitHub repo:

```
ARGOCD_HOST = your-oracle-vm-public-ip
ARGOCD_TOKEN = <Argo CD API token>
```

## 🔍 Monitoring & Troubleshooting

### Docker Compose

```bash
# View logs
docker-compose logs -f backend
docker-compose logs -f frontend

# Access pod shell
docker-compose exec backend bash

# Health check
curl http://localhost:5000/health
```

### Minikube

```bash
# Pod status
kubectl get pods -n dev
kubectl describe pod <POD_NAME> -n dev

# Pod logs
kubectl logs -f deployment/backend -n dev

# Shell access
kubectl exec -it deployment/backend -n dev -- bash
```

### Oracle K3s

```bash
# SSH to node
ssh -i oci_key.pem ubuntu@<PUBLIC_IP>

# View deployments
sudo k3s kubectl get deployments
sudo k3s kubectl get ingress

# Check Argo CD
sudo k3s kubectl get applications -n argocd
```

## 🎯 CI/CD Pipeline

### dev branch (Local Integration)
1. Push to `dev` branch
2. GitHub Actions Self-Hosted Runner (on your laptop) triggers
3. Builds images using `minikube docker-env`
4. Deploys to Minikube `dev` namespace
5. Runs integration tests

### main branch (Production)
1. Push to `main` branch
2. GitHub Actions (cloud runner) triggers
3. Builds Docker images
4. Pushes to GHCR (image tag: `latest` + git SHA)
5. Triggers Argo CD webhook
6. Argo CD syncs K3s cluster to Git state
7. New pods start with updated images

## 🚢 Deployment Workflow

```
Your Code Change
        ↓
Commit & Push to main branch
        ↓
GitHub Actions builds & pushes to GHCR
        ↓
Images tagged: latest, {SHA}
        ↓
Argo CD detects image change
        ↓
Kubernetes automatically pulls new images
        ↓
RollingUpdate strategy ensures zero downtime
        ↓
Old pods terminated, new pods start
        ↓
Application live on app.yourdomain.com
```

## 🔐 Security Considerations

- ✅ HTTPS everywhere (Let's Encrypt via Cert-Manager)
- ✅ No credentials in code (use GitHub Secrets + Kubernetes Secrets)
- ✅ CORS enabled (customize for your domain)
- ✅ Health checks prevent bad deployments
- ✅ Resource limits prevent resource exhaustion
- ✅ Network policies isolate namespaces

## 💰 Cost Estimate

Oracle Always Free Tier (sufficient for this setup):
- ✅ 2x ARM Ampere A1 Compute (4 OCPU, 24 GB RAM)
- ✅ 100 GB boot volume
- ✅ Always free (no time limit)

**Estimated Total Cost**: **$0/month** (within Always Free tier)

## 🤝 Contributing

1. Create feature branch from `dev`: `git checkout -b feature/my-feature`
2. Make changes locally with Docker Compose
3. Push to `dev` for integration testing via Minikube
4. Open PR to `main`
5. After review, merge to trigger production deployment

## 📖 Next Steps

1. **Read** [02-LOCAL-DEVELOPMENT.md](./docs/02-LOCAL-DEVELOPMENT.md) to set up Docker Compose
2. **Follow** [03-ORACLE-CLOUD-SETUP.md](./docs/03-ORACLE-CLOUD-SETUP.md) to deploy to Oracle Cloud
3. **Setup** [04-MINIKUBE-INTEGRATION.md](./docs/04-MINIKUBE-INTEGRATION.md) for local K8s testing
4. **Configure** [05-CICD-PIPELINES.md](./docs/05-CICD-PIPELINES.md) GitHub Actions workflows
5. **Understand** [06-ARGO-CD-GITOPS.md](./docs/06-ARGO-CD-GITOPS.md) GitOps flow

## 📞 Support

For detailed troubleshooting and advanced configuration, refer to the docs folder.

---

**Built with**: ASP.NET Core 10.0 | Angular | Kubernetes | Argo CD | Oracle Cloud
