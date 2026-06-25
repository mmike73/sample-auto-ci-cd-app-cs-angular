# CI/CD Pipelines with GitHub Actions

This guide covers automated building, testing, and deployment workflows for all three environments.

## Architecture Overview

```
Your Repository (GitHub)
│
├── BRANCHES
│   ├── dev_* (feature branches)
│   │   └── Manual local testing with Docker Compose
│   │
│   ├── dev (integration branch)
│   │   └── [Trigger] → Self-Hosted Runner on Laptop
│   │       └── Build images (minikube docker-env)
│   │           Deploy to Minikube
│   │           Run integration tests
│   │
│   └── main (production branch)
│       └── [Trigger] → GitHub Actions (GHCR)
│           └── Build images
│               Push to GHCR
│               Trigger Argo CD webhook
│               Deploy to Oracle K3s
│
└── WORKFLOWS
    ├── .github/workflows/dev-deploy.yaml       (dev → Minikube)
    ├── .github/workflows/prod-deploy.yaml      (main → Oracle K3s)
    └── .github/workflows/docker-build-test.yaml (Pull Requests)
```

## Workflow 1: Development Deployment (dev branch → Minikube)

```yaml
# .github/workflows/dev-deploy.yaml

name: Deploy to Minikube (dev branch)

on:
  push:
    branches:
      - dev

env:
  REGISTRY: ghcr.io
  IMAGE_NAME_BACKEND: ${{ github.repository }}/backend
  IMAGE_NAME_FRONTEND: ${{ github.repository }}/frontend

jobs:
  build-and-deploy:
    runs-on: self-hosted  # GitHub Actions runner on your laptop
    
    steps:
      - name: Checkout repository
        uses: actions/checkout@v4

      - name: Setup Minikube Docker Environment
        run: |
          eval $(minikube docker-env)
          echo "DOCKER_HOST=$DOCKER_HOST" >> $GITHUB_ENV

      - name: Build Backend Image (Minikube)
        run: |
          eval $(minikube docker-env)
          docker build \
            --tag backend:latest \
            --tag backend:${{ github.sha }} \
            ./backend

      - name: Build Frontend Image (Minikube)
        run: |
          eval $(minikube docker-env)
          docker build \
            --tag frontend:latest \
            --tag frontend:${{ github.sha }} \
            ./frontend

      - name: Deploy to Minikube
        run: |
          kubectl apply -f infrastructure/minikube/
          kubectl set image deployment/backend backend=backend:${{ github.sha }} -n dev || true
          kubectl set image deployment/frontend frontend=frontend:${{ github.sha }} -n dev || true

      - name: Wait for Rollout
        run: |
          kubectl rollout status deployment/backend -n dev --timeout=5m
          kubectl rollout status deployment/frontend -n dev --timeout=5m

      - name: Run Integration Tests
        run: |
          kubectl wait --for=condition=ready pod -l app=backend -n dev --timeout=60s
          BACKEND_POD=$(kubectl get pod -l app=backend -n dev -o jsonpath='{.items[0].metadata.name}')
          kubectl exec -n dev $BACKEND_POD -- curl -f http://localhost:8080/health

      - name: Get Access URL
        run: |
          echo "✅ Deployment successful!"
          echo "Access your app at: http://$(minikube ip)"
          echo "Or add to /etc/hosts and use: http://app.local"
```

## Workflow 2: Production Deployment (main branch → Oracle K3s)

```yaml
# .github/workflows/prod-deploy.yaml

name: Deploy to Oracle K3s (main branch)

on:
  push:
    branches:
      - main

env:
  REGISTRY: ghcr.io
  IMAGE_NAME_BACKEND: ${{ github.repository }}/backend
  IMAGE_NAME_FRONTEND: ${{ github.repository }}/frontend

jobs:
  build-and-push:
    runs-on: ubuntu-latest  # GitHub-hosted runner
    permissions:
      contents: read
      packages: write

    steps:
      - name: Checkout repository
        uses: actions/checkout@v4

      - name: Set up Docker Buildx
        uses: docker/setup-buildx-action@v3

      - name: Log in to GHCR
        uses: docker/login-action@v3
        with:
          registry: ${{ env.REGISTRY }}
          username: ${{ github.actor }}
          password: ${{ secrets.GITHUB_TOKEN }}

      - name: Build and Push Backend
        uses: docker/build-push-action@v5
        with:
          context: ./backend
          push: true
          tags: |
            ${{ env.REGISTRY }}/${{ env.IMAGE_NAME_BACKEND }}:latest
            ${{ env.REGISTRY }}/${{ env.IMAGE_NAME_BACKEND }}:${{ github.sha }}
          cache-from: type=gha
          cache-to: type=gha,mode=max

      - name: Build and Push Frontend
        uses: docker/build-push-action@v5
        with:
          context: ./frontend
          push: true
          tags: |
            ${{ env.REGISTRY }}/${{ env.IMAGE_NAME_FRONTEND }}:latest
            ${{ env.REGISTRY }}/${{ env.IMAGE_NAME_FRONTEND }}:${{ github.sha }}
          cache-from: type=gha
          cache-to: type=gha,mode=max

  trigger-argo-sync:
    needs: build-and-push
    runs-on: ubuntu-latest
    
    steps:
      - name: Trigger Argo CD Sync
        run: |
          curl -X POST \
            -H "Authorization: Bearer ${{ secrets.ARGOCD_TOKEN }}" \
            -H "Content-Type: application/json" \
            https://${{ secrets.ARGOCD_HOST }}/api/v1/applications/frontend/sync \
            -d '{"syncPolicy": null, "dryRun": false, "strategy": {"sync": {}}}'
          
          curl -X POST \
            -H "Authorization: Bearer ${{ secrets.ARGOCD_TOKEN }}" \
            -H "Content-Type: application/json" \
            https://${{ secrets.ARGOCD_HOST }}/api/v1/applications/backend/sync \
            -d '{"syncPolicy": null, "dryRun": false, "strategy": {"sync": {}}}'

      - name: Notify Deployment
        run: |
          echo "✅ Images pushed to GHCR and Argo CD sync triggered!"
          echo "View deployment: https://${{ secrets.ARGOCD_HOST }}"
```

## Workflow 3: Pull Request Testing

```yaml
# .github/workflows/docker-build-test.yaml

name: Test Build (Pull Requests)

on:
  pull_request:
    branches:
      - dev
      - main

env:
  REGISTRY: ghcr.io
  IMAGE_NAME_BACKEND: ${{ github.repository }}/backend
  IMAGE_NAME_FRONTEND: ${{ github.repository }}/frontend

jobs:
  test-backend:
    runs-on: ubuntu-latest
    
    steps:
      - name: Checkout
        uses: actions/checkout@v4

      - name: Set up Docker Buildx
        uses: docker/setup-buildx-action@v3

      - name: Build Backend Image
        uses: docker/build-push-action@v5
        with:
          context: ./backend
          push: false
          load: true  # Load into Docker daemon for testing
          tags: backend:test

      - name: Test Backend Image
        run: |
          docker run --rm backend:test dotnet --version
          echo "✅ Backend image builds successfully"

  test-frontend:
    runs-on: ubuntu-latest
    
    steps:
      - name: Checkout
        uses: actions/checkout@v4

      - name: Set up Docker Buildx
        uses: docker/setup-buildx-action@v3

      - name: Build Frontend Image
        uses: docker/build-push-action@v5
        with:
          context: ./frontend
          push: false
          load: true
          tags: frontend:test

      - name: Test Frontend Image
        run: |
          docker run --rm frontend:test node --version
          echo "✅ Frontend image builds successfully"
```

## GitHub Secrets Configuration

Add these secrets to your GitHub repository settings:

**For dev branch (Minikube):**
- None required (self-hosted runner already has `minikube` access)

**For main branch (Production):**
```
ARGOCD_HOST = your-oracle-vm-ip.com
ARGOCD_TOKEN = <Argo CD API token>
```

### Generate Argo CD API Token

```bash
# SSH to Oracle K3s node
ssh ubuntu@<ORACLE_IP>

# Get admin token
sudo k3s kubectl -n argocd exec -it deployment/argocd-server -- \
  argocd admin initial-password

# Or create a service account token
sudo k3s kubectl -n argocd exec deployment/argocd-server -- \
  argocd account generate-token --account github-actions
```

## Environment-Specific Configuration

### Branch Protection Rules

Set these in GitHub repository settings:

**dev branch:**
- ✅ Require status checks to pass
- ✅ Require branches to be up to date
- ✅ Allow auto-merge
- Status checks: `test-backend`, `test-frontend`

**main branch:**
- ✅ Require pull request reviews
- ✅ Require status checks to pass
- ✅ Dismiss stale PR approvals
- ✅ Require branches to be up to date
- Reviewers required: 1
- Status checks: `test-backend`, `test-frontend`, `build-and-push`

## Monitoring Workflows

### View Workflow Status

```bash
# List all workflow runs
gh run list --repo <YOUR_ORG>/<YOUR_REPO>

# View specific run
gh run view <RUN_ID> --repo <YOUR_ORG>/<YOUR_REPO>

# Stream logs
gh run watch <RUN_ID> --repo <YOUR_ORG>/<YOUR_REPO>
```

### Trigger Workflow Manually

```bash
# Dispatch workflow run
gh workflow run dev-deploy.yaml --ref dev

# View available workflows
gh workflow list
```

## Troubleshooting

### Self-Hosted Runner Issues

```bash
# Check runner status
cd ~/github-runner
./run.sh

# View runner logs
tail -f _diag/MyRunner_*.log

# Restart runner
./svc.sh stop
./svc.sh start

# Uninstall and reconfigure
./svc.sh uninstall
./config.sh --url https://github.com/YOUR_ORG/YOUR_REPO --token <NEW_TOKEN>
./svc.sh install
./svc.sh start
```

### Minikube Docker Environment Not Available

```bash
# In self-hosted runner, ensure Docker env is set
# Add to ~/.bashrc or ~/.zshrc:
export PATH="/usr/local/bin:$PATH"
eval $(minikube docker-env)

# Or in workflow step:
- run: eval $(minikube docker-env) && docker build ...
```

### GHCR Push Fails

```bash
# Verify GITHUB_TOKEN has write permissions
# In GitHub: Settings → Developer settings → Personal access tokens
# Required scopes: repo, write:packages, read:packages
```

## Next Steps

- See [03-ORACLE-CLOUD-SETUP.md](./03-ORACLE-CLOUD-SETUP.md) for production infrastructure
- See [06-ARGO-CD-GITOPS.md](./06-ARGO-CD-GITOPS.md) for GitOps configuration
