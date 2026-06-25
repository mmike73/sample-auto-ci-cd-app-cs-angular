# Minikube Local Integration Environment

This guide covers setting up Minikube for local Kubernetes testing before production deployment.

## Architecture Overview

```
Your Laptop
┌─────────────────────────────────────────────────────────────┐
│                                                               │
│  ┌─────────────────────────────────────────────────────────┐ │
│  │              Minikube (Docker Driver)                    │ │
│  │                                                           │ │
│  │  ┌──────────────────┐        ┌──────────────────────┐   │ │
│  │  │  dev namespace   │        │  default namespace   │   │ │
│  │  │                  │        │                      │   │ │
│  │  │  Backend Pod     │        │  Traefik Ingress     │   │ │
│  │  │  Frontend Pod    │        │  (localhost:80/443)  │   │ │
│  │  └──────────────────┘        └──────────────────────┘   │ │
│  │                                                           │ │
│  └─────────────────────────────────────────────────────────┘ │
│                          ▲                                     │
│                          │                                     │
│  ┌─────────────────────────────────────────────────────────┐ │
│  │  GitHub Actions Self-Hosted Runner                      │ │
│  │  (Triggered on dev branch merge)                         │ │
│  │                                                           │ │
│  │  1. Build images using: minikube docker-env             │ │
│  │  2. Deploy to minikube dev namespace                    │ │
│  │  3. Run integration tests                               │ │
│  └─────────────────────────────────────────────────────────┘ │
│                          ▲                                     │
│                          │                                     │
│                    GitHub (dev branch)                         │
│                                                               │
└─────────────────────────────────────────────────────────────┘
```

## Prerequisites

### Install Required Tools

```bash
# Homebrew (macOS)
brew install minikube kubectl docker

# Or download directly
# kubectl: https://kubernetes.io/docs/tasks/tools/
# Minikube: https://minikube.sigs.k8s.io/docs/start/
```

### Verify Installation

```bash
minikube version
kubectl version --client
docker --version
```

## Step 1: Configure Minikube

### 1.1 Start Minikube with Docker Driver

```bash
# Start Minikube
minikube start \
  --driver=docker \
  --cpus=4 \
  --memory=8192 \
  --disk-size=50g \
  --kubernetes-version=v1.28.5 \
  --addons=ingress,metrics-server

# Verify cluster is running
minikube status
kubectl get nodes
kubectl get pods -A
```

### 1.2 Enable Required Add-ons

```bash
# Enable Ingress controller
minikube addons enable ingress

# Enable Metrics Server (for HPA)
minikube addons enable metrics-server

# Verify
kubectl get deployment -n ingress-nginx
kubectl get deployment -n kube-system -l k8s-app=metrics-server
```

### 1.3 Configure Docker Registry Access

```bash
# Get Docker environment variables for Minikube
eval $(minikube docker-env)

# This makes docker commands use Minikube's Docker daemon
# So images you build are available to Minikube without pushing to registry

# To revert to your local Docker:
# eval $(minikube docker-env --unset)
```

## Step 2: Setup Namespaces

```bash
# Create development namespace
kubectl create namespace dev

# Verify
kubectl get namespace
```

## Step 3: Build and Deploy via Self-Hosted Runner

### 3.1 Install GitHub Actions Runner on Your Laptop

```bash
# Create directory
mkdir -p ~/github-runner && cd ~/github-runner

# Download latest runner
curl -O -L https://github.com/actions/runner/releases/download/v2.410.1/actions-runner-osx-arm64-2.410.1.tar.gz
tar xzf ./actions-runner-osx-arm64-2.410.1.tar.gz

# Configure runner
./config.sh --url https://github.com/YOUR_ORG/YOUR_REPO --token <GITHUB_TOKEN>
# (Token generated at: Settings → Developer settings → Personal access tokens → Tokens (classic))

# Install as service (optional)
./svc.sh install

# Start runner
./run.sh
```

### 3.2 Configure Runner for Minikube

```bash
# Add to ~/.bashrc or ~/.zshrc (so runner can access minikube)
export PATH="/usr/local/bin:$PATH"
eval $(minikube docker-env)
```

## Step 4: Create Minikube-Specific Manifests

### 4.1 Create dev Deployment

```bash
# infrastructure/minikube/backend-deployment.yaml
kubectl apply -f - <<'EOF'
apiVersion: apps/v1
kind: Deployment
metadata:
  name: backend
  namespace: dev
spec:
  replicas: 1
  selector:
    matchLabels:
      app: backend
  template:
    metadata:
      labels:
        app: backend
    spec:
      containers:
      - name: backend
        image: backend:latest
        imagePullPolicy: Never  # Use local Docker image from Minikube
        ports:
        - containerPort: 8080
        env:
        - name: ASPNETCORE_ENVIRONMENT
          value: "Development"
        - name: ASPNETCORE_URLS
          value: "http://+:8080"
---
apiVersion: v1
kind: Service
metadata:
  name: backend-service
  namespace: dev
spec:
  selector:
    app: backend
  ports:
  - protocol: TCP
    port: 8080
    targetPort: 8080
  type: ClusterIP
EOF
```

### 4.2 Create Frontend Deployment

```bash
# infrastructure/minikube/frontend-deployment.yaml
kubectl apply -f - <<'EOF'
apiVersion: apps/v1
kind: Deployment
metadata:
  name: frontend
  namespace: dev
spec:
  replicas: 1
  selector:
    matchLabels:
      app: frontend
  template:
    metadata:
      labels:
        app: frontend
    spec:
      containers:
      - name: frontend
        image: frontend:latest
        imagePullPolicy: Never
        ports:
        - containerPort: 80
---
apiVersion: v1
kind: Service
metadata:
  name: frontend-service
  namespace: dev
spec:
  selector:
    app: frontend
  ports:
  - protocol: TCP
    port: 80
    targetPort: 80
  type: ClusterIP
EOF
```

### 4.3 Create Ingress for Local Access

```bash
# infrastructure/minikube/ingress.yaml
kubectl apply -f - <<'EOF'
apiVersion: networking.k8s.io/v1
kind: Ingress
metadata:
  name: app-ingress
  namespace: dev
spec:
  ingressClassName: nginx
  rules:
  - host: app.local
    http:
      paths:
      - path: /
        pathType: Prefix
        backend:
          service:
            name: frontend-service
            port:
              number: 80
      - path: /api
        pathType: Prefix
        backend:
          service:
            name: backend-service
            port:
              number: 8080
EOF
```

## Step 5: Build and Deploy via GitHub Actions

The self-hosted runner will execute this workflow when you push to the `dev` branch:

```yaml
# .github/workflows/dev-deploy.yaml (see docs/05-CICD-PIPELINES.md)

name: Deploy to Minikube (dev branch)

on:
  push:
    branches: [dev]

jobs:
  build-and-deploy:
    runs-on: self-hosted  # Your laptop's runner
    steps:
      - uses: actions/checkout@v4

      - name: Setup Minikube
        run: |
          eval $(minikube docker-env)
          minikube status

      - name: Build Backend Image
        run: |
          eval $(minikube docker-env)
          docker build -t backend:latest ./backend

      - name: Build Frontend Image
        run: |
          eval $(minikube docker-env)
          docker build -t frontend:latest ./frontend

      - name: Deploy to Minikube
        run: |
          kubectl apply -f infrastructure/minikube/backend-deployment.yaml
          kubectl apply -f infrastructure/minikube/frontend-deployment.yaml
          kubectl apply -f infrastructure/minikube/ingress.yaml
          kubectl rollout restart deployment/backend -n dev
          kubectl rollout restart deployment/frontend -n dev

      - name: Wait for Rollout
        run: |
          kubectl rollout status deployment/backend -n dev
          kubectl rollout status deployment/frontend -n dev

      - name: Run Integration Tests
        run: |
          # Wait for service to be ready
          kubectl wait --for=condition=ready pod -l app=backend -n dev --timeout=60s
          
          # Example: curl backend health check
          kubectl exec -n dev deployment/backend -- curl -f http://localhost:8080/health || true
```

## Local Access via Minikube

### Get Minikube IP

```bash
minikube ip
# Usually 192.168.49.2
```

### Add to /etc/hosts

```bash
# macOS/Linux
sudo bash -c 'echo "$(minikube ip) app.local" >> /etc/hosts'

# Windows (as Administrator)
# Add to C:\Windows\System32\drivers\etc\hosts:
# <MINIKUBE_IP> app.local
```

### Access Application

```bash
# Browser
open http://app.local

# CLI
curl http://app.local
curl http://app.local/api/items
```

## Troubleshooting

### Check Pod Status

```bash
# View all pods in dev namespace
kubectl get pods -n dev

# View pod details
kubectl describe pod <POD_NAME> -n dev

# View pod logs
kubectl logs <POD_NAME> -n dev
kubectl logs -f deployment/backend -n dev
```

### Restart Deployment

```bash
kubectl rollout restart deployment/backend -n dev
kubectl rollout status deployment/backend -n dev
```

### Access Pod Shell

```bash
# Interactive shell
kubectl exec -it deployment/backend -n dev -- bash

# Run command
kubectl exec deployment/backend -n dev -- curl http://localhost:8080/health
```

### Clear Minikube

```bash
# Stop cluster
minikube stop

# Delete cluster
minikube delete

# Start fresh
minikube start --driver=docker ...
```

### Verify Docker Environment Variable

```bash
# Check if docker-env is correctly set
echo $DOCKER_HOST

# If empty, run:
eval $(minikube docker-env)
```

## Advanced: Load Balancer on Minikube

To access services via LoadBalancer type (like in production):

```bash
# Install MetalLB
minikube addons enable metallb

# Configure MetalLB IP pool (use minikube IP range)
minikube addons configure metallb
# Enter IP pool start: 192.168.49.240
# Enter IP pool end: 192.168.49.250

# Verify
kubectl get svc -A
```

## Destroy and Recreate

```bash
# Remove all deployments
kubectl delete all --all -n dev

# Alternatively, delete entire namespace
kubectl delete namespace dev

# Create fresh
kubectl create namespace dev
```

## Next Steps

- See [05-CICD-PIPELINES.md](./05-CICD-PIPELINES.md) for complete GitHub Actions setup
- See [02-LOCAL-DEVELOPMENT.md](./02-LOCAL-DEVELOPMENT.md) for Docker Compose local dev
- See [03-ORACLE-CLOUD-SETUP.md](./03-ORACLE-CLOUD-SETUP.md) for production on Oracle Cloud
