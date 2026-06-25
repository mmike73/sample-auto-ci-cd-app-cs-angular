# GitHub Secrets Configuration Guide

This guide explains how to set up GitHub Secrets for your hybrid CI/CD pipeline.

## 🔐 What Are GitHub Secrets?

GitHub Secrets are encrypted environment variables stored securely in GitHub. They:
- ✅ Are encrypted at rest
- ✅ Are never logged or displayed in workflow output
- ✅ Can be used in GitHub Actions workflows
- ✅ Are scoped to repository, organization, or environment

## 📍 Where to Add Secrets

### For Repository Secrets:
1. Go to GitHub repository → **Settings**
2. Select **Secrets and variables** → **Actions**
3. Click **New repository secret**
4. Enter name and value

### For Environment Secrets:
1. Go to **Settings** → **Environments**
2. Select or create environment (e.g., "production")
3. Add environment secrets (override repository secrets)

## 🔑 Required Secrets for Your Setup

### For Production Deployment (main branch)

```
ARGOCD_HOST              Your Oracle VM public IP address
ARGOCD_TOKEN             Argo CD API authentication token
ARGOCD_PASSWORD          Argo CD admin password (optional)
```

### Optional: For Docker Registry (if private)

```
GHCR_USERNAME            GitHub username
GHCR_TOKEN               GitHub personal access token
DOCKER_USERNAME          Docker Hub username (if using)
DOCKER_PASSWORD          Docker Hub password (if using)
```

### Optional: For Cloud Services

```
OCI_API_KEY              Oracle Cloud API key
OCI_COMPARTMENT_ID       Oracle Cloud compartment ID
AWS_ACCESS_KEY_ID        AWS access key (if using)
AWS_SECRET_ACCESS_KEY    AWS secret key (if using)
```

## 📋 Step-by-Step Setup

### Step 1: Generate Argo CD Token

```bash
# SSH to your Oracle K3s node
ssh -i oci_key.pem ubuntu@<YOUR_ORACLE_IP>

# Get Argo CD admin password
kubectl -n argocd get secret argocd-initial-admin-secret \
  -o jsonpath="{.data.password}" | base64 -d

# Login to Argo CD (from your local machine)
argocd login <YOUR_ORACLE_IP>:443 \
  --username admin \
  --password <PASSWORD_FROM_ABOVE>

# Generate API token
argocd account generate-token --account github-actions
# This outputs a long token string - copy it
```

### Step 2: Add to GitHub Secrets

1. Go to GitHub: **Settings** → **Secrets and variables** → **Actions**
2. Click **New repository secret**
3. Create secret `ARGOCD_HOST`:
   - **Name**: `ARGOCD_HOST`
   - **Value**: `your-oracle-vm-public-ip.com` (or IP address)
   - Click **Add secret**

4. Create secret `ARGOCD_TOKEN`:
   - **Name**: `ARGOCD_TOKEN`
   - **Value**: `<paste the token from Step 1>`
   - Click **Add secret**

### Step 3: Verify in Workflows

Check `.github/workflows/prod-deploy.yaml`:

```yaml
env:
  ARGOCD_TOKEN: ${{ secrets.ARGOCD_TOKEN }}
  ARGOCD_HOST: ${{ secrets.ARGOCD_HOST }}
```

## 🛡️ Security Best Practices

### ✅ DO

- ✅ Rotate tokens regularly (generate new ones)
- ✅ Use GitHub Personal Access Tokens with minimum required scopes
- ✅ Create separate secrets for different environments
- ✅ Use environment-level secrets for sensitive production data
- ✅ Audit secret usage in workflow logs (masked output)
- ✅ Never print secrets to logs
- ✅ Use short-lived tokens where possible

### ❌ DON'T

- ❌ Don't commit secrets to Git
- ❌ Don't hardcode credentials in code
- ❌ Don't print secrets in workflow steps
- ❌ Don't use shared/generic credentials
- ❌ Don't expose secrets in build artifacts
- ❌ Don't commit .env files
- ❌ Don't share secrets via email or chat

## 🔒 Using Secrets in Workflows

### Example 1: Using Secret in Environment Variable

```yaml
jobs:
  deploy:
    runs-on: ubuntu-latest
    steps:
      - name: Deploy with Argo CD
        env:
          ARGOCD_TOKEN: ${{ secrets.ARGOCD_TOKEN }}
          ARGOCD_HOST: ${{ secrets.ARGOCD_HOST }}
        run: |
          curl -X POST \
            -H "Authorization: Bearer $ARGOCD_TOKEN" \
            https://$ARGOCD_HOST/api/v1/applications/backend/sync
```

### Example 2: Using Secret as Input

```yaml
jobs:
  build:
    runs-on: ubuntu-latest
    steps:
      - uses: docker/login-action@v3
        with:
          registry: ghcr.io
          username: ${{ github.actor }}
          password: ${{ secrets.GITHUB_TOKEN }}
```

### Example 3: Secure Logging

```yaml
steps:
  - name: Configure credentials
    env:
      SECRET_KEY: ${{ secrets.SECRET_KEY }}
    run: |
      # Secret values are automatically masked in logs
      echo "Configured (secret is hidden)"
      # Output: Configured (secret is hidden)
      # Actual secret value never appears
```

## 🔍 How Secrets Are Masked

GitHub Actions automatically masks secret values:

```
Before:     echo "My password is: super_secret_123"
After:      echo "My password is: ***"
```

Any of your secret values in logs appear as `***`.

## 📝 Checking Secret Usage

### View Workflow Run Logs

1. Go to **Actions** tab
2. Select workflow run
3. Click job name to expand
4. View logs (secrets will be masked)

### Check for Accidental Exposure

1. **Settings** → **Secrets and variables** → **Actions**
2. Review what's stored
3. Rotate any exposed secrets immediately

## 🚨 If a Secret is Exposed

**IMMEDIATELY**:

1. **Revoke** the secret (e.g., delete GitHub token, reset password)
2. **Create** a new secret with same name
3. **Update** GitHub secret with new value
4. **Rotate** other related secrets
5. **Review** logs for when/how it was exposed

## 📊 Secret Management Checklist

- [ ] `ARGOCD_HOST` - Your Oracle VM IP/domain
- [ ] `ARGOCD_TOKEN` - Argo CD API token
- [ ] `.env` file - Created locally, in `.gitignore`
- [ ] `.env.example` - Committed to Git (no secrets)
- [ ] SSH keys - Generated locally, never committed
- [ ] Database passwords - Only in GitHub Secrets or Kubernetes Secrets
- [ ] API keys - Only in GitHub Secrets or application config
- [ ] `.gitignore` - Includes all sensitive file patterns

## 🎯 Workflow Example: Using Secrets

```yaml
# .github/workflows/prod-deploy.yaml
name: Deploy to Oracle K3s

on:
  push:
    branches:
      - main

jobs:
  deploy:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4

      - name: Configure Argo CD
        env:
          ARGOCD_HOST: ${{ secrets.ARGOCD_HOST }}
          ARGOCD_TOKEN: ${{ secrets.ARGOCD_TOKEN }}
        run: |
          # These env vars are securely injected
          # They will NOT appear in logs
          echo "Syncing Argo CD applications..."
          curl -X POST \
            -H "Authorization: Bearer $ARGOCD_TOKEN" \
            https://$ARGOCD_HOST/api/v1/applications/backend/sync

      - name: Verify Deployment
        run: |
          echo "Deployment complete (credentials hidden)"
```

## 🔄 Rotating Secrets

### When to Rotate:
- Every 90 days (best practice)
- After suspected compromise
- After team member leaves
- After security audit

### How to Rotate:

1. Generate new token/password
2. Update GitHub secret with new value
3. Test in non-production first
4. Update production workflows
5. Revoke old credentials
6. Document rotation in team notes

## 📖 Additional Resources

- [GitHub Docs: Encrypted Secrets](https://docs.github.com/en/actions/security-guides/encrypted-secrets)
- [GitHub: Managing Secrets](https://docs.github.com/en/actions/reference/encrypted-secrets)
- [OWASP: Secrets Management](https://owasp.org/www-community/vulnerabilities/Sensitive_Data_Exposure)

## ✅ Verification Checklist

Before deploying:

- [ ] All required secrets are set in GitHub
- [ ] `.env` file is in `.gitignore`
- [ ] No secrets in code or documentation
- [ ] SSH keys are local-only
- [ ] Workflow logs show masked secrets (***
- [ ] Argo CD token has correct permissions
- [ ] Oracle VM IP is correct in `ARGOCD_HOST`

---

**Remember**: Secrets are never logged, printed, or exposed in your repository!
