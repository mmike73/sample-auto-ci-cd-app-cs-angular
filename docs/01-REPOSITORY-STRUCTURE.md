# Repository Structure

This is a comprehensive guide to the hybrid CI/CD monorepo structure.

## Directory Layout

```
sample-auto-ci-cd-app-cs-angular/
├── backend/
│   └── backend/                          # ASP.NET Core 10.0 Minimal API
│       ├── Program.cs                   # Main entry point with endpoints
│       ├── backend.csproj               # Project file
│       ├── Dockerfile                   # Container image
│       ├── .dockerignore                # Docker build exclusions
│       └── Properties/
│           └── launchSettings.json      # Local development settings
│
├── frontend/
│   ├── src/
│   │   ├── app/
│   │   │   ├── app.ts                   # Root component
│   │   │   ├── app.html                 # Root template
│   │   │   ├── app.routes.ts            # Routes (standalone)
│   │   │   └── services/
│   │   │       └── api.service.ts       # Backend API client (HttpClient)
│   │   ├── main.ts                      # Application bootstrap
│   │   └── index.html                   # HTML entry point
│   ├── angular.json                     # Angular CLI config
│   ├── package.json                     # NPM dependencies
│   ├── Dockerfile                       # Container image
│   ├── nginx.conf                       # Nginx reverse proxy config
│   └── .dockerignore                    # Docker build exclusions
│
├── infrastructure/
│   ├── k3s/                             # Production environment (Oracle Cloud)
│   │   ├── namespaces.yaml              # Kubernetes namespaces (prod, dev)
│   │   ├── backend-deployment.yaml      # Backend K3s deployment
│   │   ├── frontend-deployment.yaml     # Frontend K3s deployment
│   │   ├── services.yaml                # ClusterIP/NodePort services
│   │   └── ingress.yaml                 # Traefik Ingress with TLS
│   │
│   ├── argo-cd/                         # GitOps configuration
│   │   ├── values.yaml                  # Argo CD Helm values
│   │   ├── backend-application.yaml     # Backend Application resource
│   │   └── frontend-application.yaml    # Frontend Application resource
│   │
│   ├── minikube/                        # Local integration environment
│   │   └── minikube-setup.sh            # Minikube initialization script
│   │
│   └── docker-compose.yml               # Local rapid development
│
├── .github/
│   └── workflows/
│       ├── prod-deploy.yaml             # Production GitOps workflow (main branch)
│       └── dev-deploy.yaml              # Dev integration workflow (dev branch)
│
├── docs/
│   ├── 01-REPOSITORY-STRUCTURE.md       # This file
│   ├── 02-LOCAL-DEVELOPMENT.md          # Docker Compose setup
│   ├── 03-ORACLE-CLOUD-SETUP.md         # Oracle Cloud K3s production
│   ├── 04-MINIKUBE-INTEGRATION.md       # Local K8s integration
│   ├── 05-CICD-PIPELINES.md             # GitHub Actions workflows
│   └── 06-ARGO-CD-GITOPS.md             # GitOps deployment strategy
│
├── docker-compose.yml                   # Root-level Compose (symlink or alias)
├── .gitignore
├── README.md
└── .dockerignore
