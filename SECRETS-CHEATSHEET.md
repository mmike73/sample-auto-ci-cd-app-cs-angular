# 🔐 Secrets & Security Quick Reference

## What Are Secrets?

**Secrets** = Sensitive data (passwords, keys, tokens) that should NEVER be in Git

```
❌ NEVER COMMIT                 ✅ STORE IN
• API Keys                      • GitHub Secrets (CI/CD)
• Passwords                     • Kubernetes Secrets (prod)
• SSH Keys (*.pem)              • .env files (local only, .gitignore)
• Database credentials          • Azure Key Vault / AWS Secrets
• JWT/OAuth Tokens              • HashiCorp Vault
• SSL Private Certificates      • Environment variables
• Kubeconfig files              • Cloud provider secret managers
```

## Quick Setup (5 minutes)

### 1. Create Local .env File
```bash
cp .env.example .env
nano .env  # Edit with your values
# Don't commit this file - it's in .gitignore
```

### 2. Add GitHub Secrets (for CI/CD)
```
GitHub → Settings → Secrets and variables → Actions
  New secret: ARGOCD_HOST = your-oracle-ip
  New secret: ARGOCD_TOKEN = <your-token>
```

### 3. Use in Workflows
```yaml
env:
  ARGOCD_TOKEN: ${{ secrets.ARGOCD_TOKEN }}  # Auto-masked
  ARGOCD_HOST: ${{ secrets.ARGOCD_HOST }}    # Never logged
```

### 4. Load .env Locally

**C# / .NET:**
```csharp
using DotEnv.Net;
DotEnv.Load();
var apiKey = Environment.GetEnvironmentVariable("API_KEY");
```

**Node.js:**
```javascript
require('dotenv').config();
const apiKey = process.env.API_KEY;
```

**Bash:**
```bash
source .env
echo $MY_VARIABLE
```

## Files You Have

| File | Status | Purpose |
|------|--------|---------|
| `.env` | ❌ Never commit | Your local secrets |
| `.env.example` | ✅ Commit this | Template for team |
| `.gitignore` | ✅ Commit this | Prevents secret leaks |
| `docs/SECRETS-GUIDE.md` | ✅ Commit this | How to handle secrets |
| `docs/07-GITHUB-SECRETS.md` | ✅ Commit this | GitHub setup guide |

## Gitignore Protects

```
Secrets:        .env, *.pem, kubeconfig, *.key
Build:          bin/, obj/, node_modules/, dist/
IDE:            .idea/, .vscode/
Logs:           *.log, coverage/
OS:             .DS_Store, Thumbs.db
Docker:         docker-compose.override.yml
```

## Security Workflow

```
Local Dev          GitHub Actions       Kubernetes
┌─────────┐        ┌──────────┐         ┌────────────┐
│ .env    │        │ Secrets  │         │ k8s Secret │
│(git     │   →    │(GitHub   │    →    │(mounted    │
│ignored) │        │masked)   │         │in pod)     │
└─────────┘        └──────────┘         └────────────┘
```

## DO's & DON'Ts

### ✅ DO
- Store secrets in `.env` (local) or GitHub Secrets
- Use `${{ secrets.NAME }}` in workflows
- Rotate secrets regularly (90 days)
- Create separate secrets for different environments
- Use short-lived tokens where possible
- Document what each secret is for

### ❌ DON'T
- Commit `.env` file
- Hardcode credentials in code
- Print secrets to logs
- Share secrets via email/chat
- Use shared generic credentials
- Keep expired credentials around
- Store secrets in comments

## Your Project's Secrets

For this hybrid CI/CD setup:

**Local Development (in .env):**
```env
ASPNETCORE_ENVIRONMENT=Development
API_BASE_URL=http://localhost:5000
(No sensitive values needed for local dev)
```

**GitHub Actions (in GitHub Secrets):**
```
ARGOCD_HOST = your-oracle-public-ip.com
ARGOCD_TOKEN = <argo-cd-api-token>
```

**Kubernetes Production (via kubectl):**
```bash
kubectl create secret generic github-token \
  --from-literal=token=<your-github-token>
```

## Verification Commands

```bash
# Verify .gitignore works
git status  # .env should NOT appear

# Check what would be committed
git add --dry-run .

# View secrets in GitHub Secrets
# Go to: Settings → Secrets and variables → Actions

# Check workflow logs (secrets masked)
# Go to: Actions → Workflow run → Click job → View logs
# Secrets appear as: ***
```

## If You Accidentally Expose a Secret

1. **IMMEDIATELY revoke** the credential (reset password, delete token)
2. Create new secret with same name
3. Update GitHub Secrets with new value
4. Scan git history for exposure: `git log -p -S 'secret-value'`
5. Brief your team about rotation

## Where to Add Different Types of Secrets

| Secret Type | Local Dev | GitHub | Kubernetes |
|-------------|-----------|--------|-----------|
| API Keys | .env | Secrets | Secret |
| Passwords | .env | Secrets | Secret |
| SSH Keys | ~/.ssh/ | Never! | Never! |
| Tokens | .env | Secrets | Secret |
| DB Creds | .env | Secrets | Secret |
| Kubeconfig | ~/.kube/ | Never! | Never! |

## Reading the Docs

1. `docs/SECRETS-GUIDE.md` - Comprehensive secrets handling
2. `docs/07-GITHUB-SECRETS.md` - GitHub Actions setup
3. `.env.example` - What variables you need

## Key Takeaways

- 🔐 Secrets = passwords, API keys, tokens, credentials
- ❌ Never commit secrets to Git
- ✅ Use .env for local dev (in .gitignore)
- ✅ Use GitHub Secrets for CI/CD workflows
- ✅ Use Kubernetes Secrets for production
- 🔄 Rotate secrets every 90 days
- 📋 Your .gitignore has 595 lines of protection

---

**Remember**: A leaked secret is a security breach. Always think before committing! 🔐
