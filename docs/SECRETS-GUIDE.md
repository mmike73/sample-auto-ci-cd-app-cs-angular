## What Are Secrets?

**Secrets** are sensitive data that should **NEVER** be committed to Git. They include:

- 🔐 **API Keys** - Third-party service credentials
- 🔐 **Passwords** - Database, user, admin credentials
- 🔐 **Tokens** - JWT, OAuth, GitHub, Argo CD tokens
- 🔐 **Database Credentials** - Connection strings, usernames, passwords
- 🔐 **SSH Keys** - Private SSH keys (.pem, .key files)
- 🔐 **SSL Certificates** - Private certificates
- 🔐 **Environment Secrets** - .env files with sensitive data
- 🔐 **API Endpoints** - Internal URLs
- 🔐 **Configuration Files** - With credentials embedded

## Why Not Commit Secrets?

❌ **Security Risk**: Anyone with repo access gets credentials  
❌ **Audit Trail**: Secrets appear in Git history forever  
❌ **Impossible to Revoke**: Can't delete from Git history easily  
❌ **Public Repos**: Exposed to entire internet  

## How to Handle Secrets Safely

### ✅ Option 1: GitHub Secrets (Recommended for CI/CD)
Store in GitHub repository settings → Secrets and variables

```yaml
# .github/workflows/prod-deploy.yaml
env:
  ARGOCD_TOKEN: ${{ secrets.ARGOCD_TOKEN }}  # Never appears in logs
  ARGOCD_HOST: ${{ secrets.ARGOCD_HOST }}
```

### ✅ Option 2: Kubernetes Secrets (For production)
Store in Kubernetes clusters

```bash
kubectl create secret generic db-credentials \
  --from-literal=username=admin \
  --from-literal=password=secretpass
```

### ✅ Option 3: Local .env Files (For local development only)
Create `.env` file locally (in .gitignore):

```env
# .env (NEVER commit this)
ASPNETCORE_ENVIRONMENT=Development
DB_PASSWORD=mysecretpassword
API_KEY=sk-1234567890
GITHUB_TOKEN=ghp_xxxxxxxxxxxxx
```

Then load in your application:

```csharp
var builder = WebApplication.CreateBuilder(args);

// Load from .env file
var envPath = Path.Combine(Directory.GetCurrentDirectory(), ".env");
if (File.Exists(envPath))
{
    var dotenv = File.ReadAllLines(envPath)
        .Select(line => line.Split('=', 2))
        .Where(parts => parts.Length == 2)
        .ToDictionary(parts => parts[0], parts => parts[1]);
    
    foreach (var item in dotenv)
    {
        Environment.SetEnvironmentVariable(item.Key, item.Value);
    }
}
```

Or use a library like `dotenv.net`:

```bash
dotnet add package dotenv.net
```

```csharp
using DotEnv.Net;

DotEnv.Load();
var apiKey = Environment.GetEnvironmentVariable("API_KEY");
```

### ✅ Option 4: Azure Key Vault / AWS Secrets Manager
For production, use cloud provider secret management.

## Examples of What NOT to Commit

```
❌ .env                          # Local environment variables
❌ *.pem                          # Private SSH keys
❌ *.key                          # Private certificates
❌ secrets.json                   # Configuration with secrets
❌ config.local.yaml             # Local overrides with credentials
❌ user-secrets/                  # Local user secrets
❌ docker-compose.override.yml   # With hardcoded credentials
❌ kubeconfig                    # Kubernetes credentials
❌ ~/.aws/credentials            # AWS credentials
❌ ~/.docker/config.json         # Docker registry credentials
```

## Your Repository Secrets Setup

For this hybrid CI/CD setup, here's what you need:

### Local Development (Ignored by Git)
```
.env                    # Load with dotenv
appsettings.local.json  # Local config overrides
kubeconfig-local       # Local kubeconfig
```

### GitHub Actions (Stored in GitHub Secrets)
```
ARGOCD_HOST            # Your Oracle VM public IP
ARGOCD_TOKEN           # Argo CD API token
DOCKER_USERNAME        # GHCR username (optional)
DOCKER_PASSWORD        # GHCR token (optional)
```

### Kubernetes (Use kubectl to create)
```bash
kubectl create secret generic db-credentials \
  --from-literal=username=admin \
  --from-literal=password=secret

kubectl create secret docker-registry ghcr-secret \
  --docker-server=ghcr.io \
  --docker-username=your-username \
  --docker-password=your-token
```

---

**Rule of Thumb**: If it contains a password, API key, or token → **DON'T COMMIT IT!**
