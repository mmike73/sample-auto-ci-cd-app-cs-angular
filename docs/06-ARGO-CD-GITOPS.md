# Argo CD and GitOps Deployment Strategy

This guide covers GitOps principles and Argo CD configuration for production deployments on Oracle K3s.

## GitOps Philosophy

> Infrastructure and applications are defined declaratively in Git. The desired state is the source of truth. Continuous reconciliation pulls the state from Git and applies it to the cluster.

**Benefits:**
- ✅ Single source of truth (Git)
- ✅ Version control for all deployments
- ✅ Automated rollbacks (revert Git commits)
- ✅ Audit trail for all changes
- ✅ Pull-based deployments (no credentials in CI/CD)
- ✅ Disaster recovery (redeploy from Git)

## Architecture

```
┌─────────────────────────────────────────────────────────┐
│                    GitHub Repository                     │
│                                                           │
│  ├── main branch                                         │
│  │   └── infrastructure/k3s/*.yaml (Kubernetes manifests)│
│  │       └── Argo CD watches this path                  │
│  │                                                        │
│  └── infrastructure/argo-cd/*.yaml (Argo apps)          │
│      └── Defines what to deploy and from where         │
└─────────────────────────────────────────────────────────┘
         ▲
         │ (Git webhook on push)
         │
┌─────────────────────────────────────────────────────────┐
│         Argo CD on Oracle K3s                            │
│                                                           │
│  ┌─────────────────────────────────────────────────┐   │
│  │    Application: Backend                         │   │
│  │    • Watches: infrastructure/k3s/backend-*.yaml│   │
│  │    • Sync: Automatic (with auto-prune)         │   │
│  │    • Status: Synced / OutOfSync / Error       │   │
│  └─────────────────────────────────────────────────┘   │
│                                                           │
│  ┌─────────────────────────────────────────────────┐   │
│  │    Application: Frontend                        │   │
│  │    • Watches: infrastructure/k3s/frontend-*.yaml│  │
│  │    • Sync: Automatic (with auto-prune)         │   │
│  │    • Status: Synced / OutOfSync / Error       │   │
│  └─────────────────────────────────────────────────┘   │
│                                                           │
│  • Continuously reconciles cluster state with Git     │
│  • Pulls new images from GHCR                         │
│  • Applies manifests automatically on changes        │
└─────────────────────────────────────────────────────────┘
         │
         │ (applies to)
         ▼
┌─────────────────────────────────────────────────────────┐
│         K3s Cluster (Oracle Cloud)                       │
│                                                           │
│  ┌──────────────────┐         ┌──────────────────────┐ │
│  │ Backend Pods     │         │ Frontend Pods       │ │
│  │ (latest from     │         │ (latest from GHCR)  │ │
│  │  GHCR)           │         │                      │ │
│  └──────────────────┘         └──────────────────────┘ │
│                                                           │
└─────────────────────────────────────────────────────────┘
```

## Step 1: Create Kubernetes Manifests

### 1.1 Backend Deployment

```yaml
# infrastructure/k3s/backend-deployment.yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: backend
  namespace: default
  labels:
    app: backend
spec:
  replicas: 2
  strategy:
    type: RollingUpdate
    rollingUpdate:
      maxSurge: 1
      maxUnavailable: 0
  selector:
    matchLabels:
      app: backend
  template:
    metadata:
      labels:
        app: backend
        version: v1
      annotations:
        prometheus.io/scrape: "true"
        prometheus.io/port: "8080"
        prometheus.io/path: "/metrics"
    spec:
      containers:
      - name: backend
        image: ghcr.io/YOUR_ORG/sample-auto-ci-cd-app-cs-angular/backend:latest
        imagePullPolicy: Always  # Always pull latest from GHCR
        ports:
        - containerPort: 8080
          name: http
          protocol: TCP
        env:
        - name: ASPNETCORE_ENVIRONMENT
          value: "Production"
        - name: ASPNETCORE_URLS
          value: "http://+:8080"
        - name: LOG_LEVEL
          value: "Information"
        livenessProbe:
          httpGet:
            path: /health/live
            port: 8080
          initialDelaySeconds: 10
          periodSeconds: 10
          timeoutSeconds: 3
          failureThreshold: 3
        readinessProbe:
          httpGet:
            path: /health/ready
            port: 8080
          initialDelaySeconds: 5
          periodSeconds: 5
          timeoutSeconds: 1
          failureThreshold: 2
        resources:
          requests:
            cpu: 100m
            memory: 256Mi
          limits:
            cpu: 500m
            memory: 512Mi
      affinity:
        podAntiAffinity:
          preferredDuringSchedulingIgnoredDuringExecution:
          - weight: 100
            podAffinityTerm:
              labelSelector:
                matchExpressions:
                - key: app
                  operator: In
                  values:
                  - backend
              topologyKey: kubernetes.io/hostname
---
apiVersion: v1
kind: Service
metadata:
  name: backend-service
  namespace: default
  labels:
    app: backend
spec:
  type: ClusterIP
  ports:
  - port: 8080
    targetPort: 8080
    protocol: TCP
    name: http
  selector:
    app: backend
```

### 1.2 Frontend Deployment

```yaml
# infrastructure/k3s/frontend-deployment.yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: frontend
  namespace: default
  labels:
    app: frontend
spec:
  replicas: 2
  strategy:
    type: RollingUpdate
    rollingUpdate:
      maxSurge: 1
      maxUnavailable: 0
  selector:
    matchLabels:
      app: frontend
  template:
    metadata:
      labels:
        app: frontend
        version: v1
    spec:
      containers:
      - name: frontend
        image: ghcr.io/YOUR_ORG/sample-auto-ci-cd-app-cs-angular/frontend:latest
        imagePullPolicy: Always
        ports:
        - containerPort: 80
          name: http
          protocol: TCP
        livenessProbe:
          httpGet:
            path: /index.html
            port: 80
          initialDelaySeconds: 10
          periodSeconds: 10
          timeoutSeconds: 3
          failureThreshold: 3
        readinessProbe:
          httpGet:
            path: /index.html
            port: 80
          initialDelaySeconds: 5
          periodSeconds: 5
          timeoutSeconds: 1
          failureThreshold: 2
        resources:
          requests:
            cpu: 50m
            memory: 128Mi
          limits:
            cpu: 200m
            memory: 256Mi
      affinity:
        podAntiAffinity:
          preferredDuringSchedulingIgnoredDuringExecution:
          - weight: 100
            podAffinityTerm:
              labelSelector:
                matchExpressions:
                - key: app
                  operator: In
                  values:
                  - frontend
              topologyKey: kubernetes.io/hostname
---
apiVersion: v1
kind: Service
metadata:
  name: frontend-service
  namespace: default
  labels:
    app: frontend
spec:
  type: ClusterIP
  ports:
  - port: 80
    targetPort: 80
    protocol: TCP
    name: http
  selector:
    app: frontend
```

### 1.3 Ingress with TLS

```yaml
# infrastructure/k3s/ingress.yaml
apiVersion: networking.k8s.io/v1
kind: Ingress
metadata:
  name: app-ingress
  namespace: default
  annotations:
    cert-manager.io/cluster-issuer: "letsencrypt-prod"
    traefik.ingress.kubernetes.io/router.entrypoints: web,websecure
    traefik.ingress.kubernetes.io/router.tls: "true"
spec:
  ingressClassName: traefik
  tls:
  - hosts:
    - app.yourdomain.com  # Replace with your domain
    secretName: app-tls-cert
  rules:
  - host: app.yourdomain.com
    http:
      paths:
      - path: /api
        pathType: Prefix
        backend:
          service:
            name: backend-service
            port:
              number: 8080
      - path: /
        pathType: Prefix
        backend:
          service:
            name: frontend-service
            port:
              number: 80
```

## Step 2: Create Argo CD Application Resources

### 2.1 Backend Application

```yaml
# infrastructure/argo-cd/backend-application.yaml
apiVersion: argoproj.io/v1alpha1
kind: Application
metadata:
  name: backend
  namespace: argocd
spec:
  project: default
  source:
    repoURL: https://github.com/YOUR_ORG/YOUR_REPO
    targetRevision: main
    path: infrastructure/k3s
    plugin:
      name: kustomize
      # Or use helm if you prefer:
      # chart: backend
      # helm:
      #   values: |
      #     image:
      #       tag: latest
  destination:
    server: https://kubernetes.default.svc
    namespace: default
  syncPolicy:
    automated:
      prune: true        # Delete resources not in Git
      selfHeal: true     # Sync when cluster drifts
      allowEmpty: false  # Prevent accidental deletion of all resources
    syncOptions:
    - CreateNamespace=true
    retry:
      limit: 5
      backoff:
        duration: 5s
        factor: 2
        maxDuration: 3m
```

### 2.2 Frontend Application

```yaml
# infrastructure/argo-cd/frontend-application.yaml
apiVersion: argoproj.io/v1alpha1
kind: Application
metadata:
  name: frontend
  namespace: argocd
spec:
  project: default
  source:
    repoURL: https://github.com/YOUR_ORG/YOUR_REPO
    targetRevision: main
    path: infrastructure/k3s
    plugin:
      name: kustomize
  destination:
    server: https://kubernetes.default.svc
    namespace: default
  syncPolicy:
    automated:
      prune: true
      selfHeal: true
      allowEmpty: false
    syncOptions:
    - CreateNamespace=true
    retry:
      limit: 5
      backoff:
        duration: 5s
        factor: 2
        maxDuration: 3m
```

## Step 3: Deploy Argo CD Applications

```bash
# From your local machine with kubeconfig set
kubectl apply -f infrastructure/argo-cd/backend-application.yaml
kubectl apply -f infrastructure/argo-cd/frontend-application.yaml

# Verify applications are created
kubectl get applications -n argocd

# Check sync status
kubectl get applications -n argocd -o wide
```

## Step 4: Access Argo CD UI

```bash
# Forward port
kubectl port-forward -n argocd svc/argocd-server 8080:443

# Navigate to https://localhost:8080
# Username: admin
# Password: (see docs/03-ORACLE-CLOUD-SETUP.md)
```

## Step 5: Trigger Deployments

### Automatic Trigger (Recommended)

When you push to `main` branch:
1. GitHub Actions builds images and pushes to GHCR
2. Images are tagged `latest` and `<SHA>`
3. Deployments use `imagePullPolicy: Always`
4. Argo CD detects new image and syncs
5. Pods are replaced with new image

### Manual Trigger

```bash
# Trigger sync manually
argocd app sync backend
argocd app sync frontend

# Force sync (ignore differences)
argocd app sync backend --force

# Sync and wait for completion
argocd app sync backend --wait
```

## Step 6: Rollback Deployments

### Via Git

```bash
# Revert commit
git revert <COMMIT_SHA>
git push origin main

# Argo CD automatically syncs to previous state
```

### Via Argo CD CLI

```bash
# Rollback to previous sync
argocd app rollback backend <REVISION_NUMBER>

# List available revisions
argocd app history backend
```

### Via Argo CD UI

1. Open https://argo-cd.yourdomain.com
2. Click Application (e.g., "backend")
3. Click "History and Rollback"
4. Select previous revision
5. Click "Rollback"

## Monitoring Argo CD

### Check Sync Status

```bash
# List all applications
kubectl get applications -n argocd

# Detailed application info
kubectl describe application backend -n argocd

# Watch for changes
kubectl get applications -n argocd -w
```

### View Application Logs

```bash
# Argo CD controller logs
kubectl logs -n argocd -f deployment/argocd-application-controller

# Application sync logs
argocd app logs backend
```

### Metrics and Health

```bash
# Check pod health
kubectl get pods -n default -o wide

# View events
kubectl get events -n default --sort-by='.lastTimestamp' | tail -20

# Check ingress status
kubectl get ingress -n default
kubectl describe ingress app-ingress -n default
```

## Advanced: Multi-Environment Setup

For staging and production:

```yaml
# infrastructure/argo-cd/backend-prod.yaml
apiVersion: argoproj.io/v1alpha1
kind: Application
metadata:
  name: backend-prod
  namespace: argocd
spec:
  project: default
  source:
    repoURL: https://github.com/YOUR_ORG/YOUR_REPO
    targetRevision: main
    path: infrastructure/k3s/production
  destination:
    server: https://kubernetes.default.svc
    namespace: prod
  syncPolicy:
    automated:
      prune: true
      selfHeal: true
---
apiVersion: argoproj.io/v1alpha1
kind: Application
metadata:
  name: backend-staging
  namespace: argocd
spec:
  project: default
  source:
    repoURL: https://github.com/YOUR_ORG/YOUR_REPO
    targetRevision: develop
    path: infrastructure/k3s/staging
  destination:
    server: https://kubernetes.default.svc
    namespace: staging
  syncPolicy:
    automated:
      prune: true
      selfHeal: true
```

## Troubleshooting

### Application Out of Sync

```bash
# Check what's different
argocd app diff backend

# Sync to Git state
argocd app sync backend

# Force sync (destructive)
argocd app sync backend --force
```

### Pods Failing to Start

```bash
# Check pod status
kubectl get pods -n default
kubectl describe pod <POD_NAME> -n default
kubectl logs <POD_NAME> -n default

# Check deployment status
kubectl describe deployment backend -n default

# View rollout history
kubectl rollout history deployment/backend -n default
```

### GHCR Image Pull Failures

```bash
# Create image pull secret (if not using public GHCR)
kubectl create secret docker-registry ghcr-secret \
  --docker-server=ghcr.io \
  --docker-username=<GITHUB_USERNAME> \
  --docker-password=<GITHUB_TOKEN> \
  --docker-email=<EMAIL>

# Add to deployment:
imagePullSecrets:
- name: ghcr-secret
```

## Next Steps

- See [05-CICD-PIPELINES.md](./05-CICD-PIPELINES.md) for GitHub Actions configuration
- See [03-ORACLE-CLOUD-SETUP.md](./03-ORACLE-CLOUD-SETUP.md) for Oracle K3s setup
