# Oracle Cloud Infrastructure Setup

This guide covers deploying your application to Oracle Cloud Infrastructure (Always Free Tier ARM VM) with K3s and GitOps.

## Architecture Overview

```
┌─────────────────────────────────────────────────────────────┐
│               Oracle Cloud Infrastructure                    │
│              (Always Free Tier ARM VM)                       │
│                                                               │
│  ┌───────────────────────────────────────────────────────┐  │
│  │                     K3s Cluster                        │  │
│  │                                                        │  │
│  │  ┌─────────────────┐         ┌─────────────────────┐ │  │
│  │  │   Argo CD       │         │  Traefik Ingress   │ │  │
│  │  │  (Namespace)    │         │  + Cert-Manager    │ │  │
│  │  └─────────────────┘         └─────────────────────┘ │  │
│  │         ▲                                 ▲           │  │
│  │         │                                 │           │  │
│  │  ┌──────┴────────┬──────────────────┬────┴─────┐    │  │
│  │  │               │                  │          │    │  │
│  │  ▼               ▼                  ▼          ▼    │  │
│  │ ┌────────┐  ┌─────────┐     ┌───────────┐ ┌────────┐ │  │
│  │ │Backend │  │ Frontend│     │ConfigMap  │ │ Secret │ │  │
│  │ │Pods    │  │ Pods    │     │ (Config)  │ │(Certs) │ │  │
│  │ └────────┘  └─────────┘     └───────────┘ └────────┘ │  │
│  │                                                        │  │
│  │          HTTPS via Let's Encrypt (Auto)              │  │
│  │                                                        │  │
│  └───────────────────────────────────────────────────────┘  │
│                                                               │
│  ┌───────────────────────────────────────────────────────┐  │
│  │           GitHub (GitOps Source)                      │  │
│  │      (main branch = production ready)                 │  │
│  └───────────────────────────────────────────────────────┘  │
│                          ▲                                    │
│                          │ (polling/webhook)                 │
│                    GitOps Sync via Argo CD                   │
│                          │                                    │
└──────────────────────────┼────────────────────────────────────┘
```

## Prerequisites

### Local Setup
- `kubectl` CLI installed
- `helm` package manager installed
- `gcloud` or `oci` CLI (optional, for management)

### Oracle Cloud Account
- Free Tier account created at oracle.com
- Always Free tier resources available:
  - 2x ARM-based Ampere A1 Compute instances (4 OCPU, 24 GB RAM total)
  - Virtual Cloud Network (VCN)
  - Load Balancer (optional)

## Step 1: Create and Configure Oracle Cloud VM

### 1.1 Launch VM Instance

1. Sign in to Oracle Cloud Console
2. Navigate to **Compute** → **Instances**
3. Click **Create Instance**
4. **Configuration**:
   - Name: `k3s-prod-node` or similar
   - Image: **Ubuntu 22.04 LTS ARM** (Ampere A1, Always Free eligible)
   - Availability Domain: Choose any
   - Instance Type: **Ampere** (ARM, CPU: 2, Memory: 12 GB recommended)
   - Boot Volume: 100 GB (included in Free Tier)
5. **Networking**:
   - VCN: Create new or use existing
   - Subnet: Public subnet (enable public IP)
   - Security Group: Create new with rules:
     - **Ingress**:
       - TCP 22 (SSH)
       - TCP 80 (HTTP)
       - TCP 443 (HTTPS)
       - TCP 6443 (K3s API)
     - **Egress**: All traffic allowed
6. **SSH Key**: Download and save (e.g., `oci_key.pem`)
7. Click **Create Instance** and wait for RUNNING state

### 1.2 Connect to Instance

```bash
# Set permissions on SSH key
chmod 600 oci_key.pem

# Connect via SSH (replace IP with your instance public IP)
ssh -i oci_key.pem ubuntu@<PUBLIC_IP>

# Update system
sudo apt update && sudo apt upgrade -y

# Install prerequisites
sudo apt install -y curl wget git htop net-tools
```

## Step 2: Install K3s on Oracle VM

### 2.1 Install K3s with Traefik

```bash
# SSH into Oracle VM
ssh -i oci_key.pem ubuntu@<PUBLIC_IP>

# Install K3s with Traefik (included by default)
# Disable service load balancer (we'll use Traefik)
curl -sfL https://get.k3s.io | \
  K3S_KUBECONFIG_MODE="644" \
  INSTALL_K3S_VERSION="v1.28.5+k3s1" \
  sh -s - server \
  --disable servicelb \
  --disable local-storage \
  --kube-apiserver-arg=feature-gates=MixedProtocolLBService=true

# Verify K3s is running
sudo k3s kubectl get nodes
sudo k3s kubectl get pods -A
```

### 2.2 Configure kubeconfig Locally

```bash
# On your local machine
mkdir -p ~/.kube

# Copy kubeconfig from Oracle VM
scp -i oci_key.pem ubuntu@<PUBLIC_IP>:/etc/rancher/k3s/k3s.yaml ~/.kube/config-oracle

# Update the server IP in the config file
sed -i '' 's/127.0.0.1/<PUBLIC_IP>/g' ~/.kube/config-oracle

# Set the kubeconfig for this session
export KUBECONFIG=~/.kube/config-oracle

# Verify connection
kubectl get nodes
kubectl cluster-info
```

## Step 3: Install Cert-Manager

### 3.1 Add Helm Repository

```bash
# Add jetstack helm repo
helm repo add jetstack https://charts.jetstack.io
helm repo update

# Create namespace
kubectl create namespace cert-manager

# Install cert-manager
helm install cert-manager jetstack/cert-manager \
  --namespace cert-manager \
  --set installCRDs=true \
  --version v1.13.2
```

### 3.2 Create ClusterIssuer for Let's Encrypt

```bash
# Create file: infrastructure/k3s/cert-manager-issuer.yaml
kubectl apply -f - <<EOF
apiVersion: cert-manager.io/v1
kind: ClusterIssuer
metadata:
  name: letsencrypt-prod
spec:
  acme:
    server: https://acme-v02.api.letsencrypt.org/directory
    email: your-email@example.com  # Replace with your email
    privateKeySecretRef:
      name: letsencrypt-prod
    solvers:
    - http01:
        ingress:
          class: traefik
EOF
```

## Step 4: Install and Configure Argo CD

### 4.1 Install Argo CD

```bash
# Create namespace
kubectl create namespace argocd

# Install Argo CD
helm repo add argo https://argoproj.github.io/argo-helm
helm repo update

helm install argocd argo/argo-cd \
  --namespace argocd \
  --set server.service.type=ClusterIP \
  --set server.autoscaling.enabled=true \
  --set server.autoscaling.minReplicas=1 \
  --set server.autoscaling.maxReplicas=2
```

### 4.2 Configure Git Repository Access

```bash
# Generate SSH key for Argo CD (optional, or use personal access token)
# For GitHub: Use HTTPS URL or deploy key

# Create secret for GitHub (replace with your values)
kubectl create secret generic github-credentials \
  --from-literal=username=<YOUR_GITHUB_USERNAME> \
  --from-literal=password=<YOUR_GITHUB_TOKEN> \
  -n argocd

# Or use SSH key
kubectl create secret generic github-ssh-key \
  --from-file=ssh-privatekey=$HOME/.ssh/id_rsa \
  -n argocd
```

### 4.3 Access Argo CD UI

```bash
# Forward port to access UI locally
kubectl port-forward -n argocd svc/argocd-server 8080:443

# Get initial admin password
kubectl -n argocd get secret argocd-initial-admin-secret -o jsonpath="{.data.password}" | base64 -d

# Navigate to https://localhost:8080
# Username: admin
# Password: <from above>
```

## Step 5: Configure Domain and Ingress

### 5.1 Point Domain to Oracle VM (Optional)

If you have a domain:

1. Login to your domain registrar
2. Add DNS A record:
   - Name: `app.yourdomain.com` (or similar)
   - Value: `<PUBLIC_IP>` of Oracle VM
3. Wait for DNS propagation (can take 15-30 min)

### 5.2 Create Ingress Resources

```bash
# infrastructure/k3s/ingress.yaml
kubectl apply -f - <<EOF
apiVersion: networking.k8s.io/v1
kind: Ingress
metadata:
  name: app-ingress
  namespace: default
  annotations:
    cert-manager.io/cluster-issuer: "letsencrypt-prod"
    traefik.ingress.kubernetes.io/router.entrypoints: web,websecure
spec:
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
EOF
```

## Step 6: Deploy via Argo CD

### 6.1 Create Application Resources

See [06-ARGO-CD-GITOPS.md](./06-ARGO-CD-GITOPS.md) for detailed Argo CD Application configuration.

### 6.2 Sync Deployments

```bash
# Via CLI
argocd app create frontend \
  --repo https://github.com/YOUR_ORG/YOUR_REPO \
  --path infrastructure/k3s \
  --dest-server https://kubernetes.default.svc

argocd app sync frontend

# Or via UI: https://localhost:8080
```

## Monitoring and Troubleshooting

### View Logs

```bash
# K3s system logs
sudo k3s kubectl logs -n kube-system -f deployment/coredns

# Argo CD logs
kubectl logs -n argocd -f deployment/argocd-application-controller

# Application logs
kubectl logs -f deployment/backend -n default
kubectl logs -f deployment/frontend -n default
```

### Check Ingress Status

```bash
kubectl get ingress -A
kubectl describe ingress app-ingress
```

### Verify Certificates

```bash
# Check certificate status
kubectl get certificates -A
kubectl describe certificate app-tls-cert

# Renew certificate manually
kubectl annotate certificate app-tls-cert cert-manager.io/issue-temporary-certificate=true --overwrite
```

### SSH Back into Node

```bash
# Restart K3s
sudo systemctl restart k3s

# Check K3s service
sudo systemctl status k3s

# View K3s logs
sudo journalctl -u k3s -f
```

## Cost Monitoring

Oracle Always Free Tier includes:
- 2× 1/8 OCPU ARM Compute instances (combined 4 OCPU)
- 24 GB RAM
- 200 GB block storage
- Outbound data transfer: 10 TB/month

Your K3s setup fits entirely within Always Free limits.

## Next Steps

- See [05-CICD-PIPELINES.md](./05-CICD-PIPELINES.md) for GitHub Actions automation
- See [06-ARGO-CD-GITOPS.md](./06-ARGO-CD-GITOPS.md) for GitOps details
- See [04-MINIKUBE-INTEGRATION.md](./04-MINIKUBE-INTEGRATION.md) for local testing before production
