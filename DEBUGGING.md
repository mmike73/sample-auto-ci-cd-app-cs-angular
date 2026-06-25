# Debugging Guide

## Frontend & Backend Integration Status

### ✅ Backend Connectivity
The **frontend and backend are currently INDEPENDENT** - they do not communicate with each other yet.

- **Backend** runs on: `http://localhost:5001` (ASP.NET Core)
- **Frontend** runs on: `http://localhost:4200` (Angular)

**Available Backend API Endpoints:**
- `GET /health` - Health check status
- `GET /health/live` - Liveness probe
- `GET /health/ready` - Readiness probe
- `GET /api/items` - Retrieve all items
- `GET /api/items/{id}` - Get specific item
- `POST /api/items` - Create new item
- `PUT /api/items/{id}` - Update item
- `DELETE /api/items/{id}` - Delete item

**Current Frontend Status:** The frontend is a basic Angular app that displays a title. It does not make any API calls to the backend yet.

---

## Quick Debugging Checklist

### 1. **Containers Not Running**
```bash
# Check container status
docker-compose ps

# Restart containers
docker-compose down
docker-compose up -d

# Wait 10-15 seconds for services to start
sleep 15 && docker-compose ps
```

### 2. **Frontend Not Accessible (http://localhost:4200)**

**Check if frontend container is running:**
```bash
docker logs frontend-app
```

**Expected output should contain:**
```
✔ Building...
➜  Local:   http://localhost:4200/
```

**If not running, check for Node version errors:**
```bash
# Should show Node 26+ 
docker run --rm node:26-alpine node --version
```

**Solution if stuck:**
```bash
# Rebuild without cache and restart
docker-compose down
docker-compose build --no-cache frontend
docker-compose up -d
```

### 3. **Backend Not Accessible (http://localhost:5001)**

**Test backend health:**
```bash
curl -v http://localhost:5001/health
```

**Expected response:**
```json
{"status":"healthy","timestamp":"2026-06-25T17:42:21.6442417Z"}
```

**Check backend logs:**
```bash
docker logs backend-app
```

**If backend is unhealthy, check port conflicts:**
```bash
lsof -i :5001
```

### 4. **Port Already In Use**

**Find what's using the port:**
```bash
# Check port 4200
lsof -i :4200

# Check port 5001
lsof -i :5001
```

**Kill the process (if safe):**
```bash
# Kill process on port 5001 (replace PID with actual)
kill -9 <PID>
```

**Or change ports in docker-compose.yml:**
```yaml
backend:
  ports:
    - "5002:8080"  # Changed from 5001

frontend:
  ports:
    - "4201:4200"  # Changed from 4200
```

### 5. **Browser Shows "Site Can't Be Reached"**

**Step 1:** Verify container is listening
```bash
docker exec frontend-app netstat -tlnp | grep 4200
```

**Step 2:** Check if port mapping is active
```bash
docker port frontend-app
```

**Expected:** `4200/tcp -> 0.0.0.0:4200`

**Step 3:** Try accessing from inside container
```bash
docker exec frontend-app wget -q -O- http://localhost:4200 | head -20
```

**Step 4:** Try from Mac terminal
```bash
curl -I http://localhost:4200
```

### 6. **Angular Dev Server Issues**

**Check for file watcher problems (ENOSPC error):**
```bash
# Increase file watchers on Mac
echo fs.inotify.max_user_watches=524288 | sudo tee -a /etc/sysctl.conf
sudo sysctl -p
```

**View full frontend logs:**
```bash
docker logs -f frontend-app
```

**Rebuild frontend in dev mode:**
```bash
docker-compose exec frontend-app npm run build
```

### 7. **Backend Compilation Errors**

**Check backend logs:**
```bash
docker logs -f backend-app
```

**Rebuild backend:**
```bash
docker-compose build --no-cache backend
docker-compose up backend -d
```

**Test specific endpoints:**
```bash
# Get all items
curl http://localhost:5001/api/items

# Get item by ID
curl http://localhost:5001/api/items/1

# Create new item
curl -X POST http://localhost:5001/api/items \
  -H "Content-Type: application/json" \
  -d '{"name":"Test Item","description":"Test","status":"Active"}'
```

---

## Common Issues & Solutions

| Issue | Symptom | Solution |
|-------|---------|----------|
| **Node version too old** | Frontend exits with version error | Update frontend Dockerfile to use Node 26 |
| **CORS error** | API calls fail with CORS error | Backend has `AllowAnyOrigin` CORS policy enabled |
| **Port conflict** | "Address already in use" | Check `lsof -i :PORT` and kill conflicting process |
| **Volume mount issue** | Changes not reflecting | Restart container with `docker-compose restart` |
| **Network connectivity** | Containers can't reach each other | Verify `app-network` is created: `docker network ls` |
| **Health check timeout** | Container marked unhealthy | Check actual health endpoint responds correctly |

---

## Network Debugging

**View Docker network:**
```bash
docker network inspect sample-auto-ci-cd-app-cs-angular_app-network
```

**Test inter-container communication:**
```bash
# From frontend container, reach backend
docker exec frontend-app curl http://backend-app:8080/health
```

**Container IPs:**
```bash
docker inspect backend-app | grep IPAddress
docker inspect frontend-app | grep IPAddress
```

---

## Performance & Resource Issues

**Check container resource usage:**
```bash
docker stats
```

**View disk space:**
```bash
docker system df
```

**Clean up unused resources:**
```bash
docker system prune -a
```

---

## Full Reset

**If everything fails, do a full reset:**
```bash
# Stop and remove everything
docker-compose down -v

# Remove images
docker rmi sample-auto-ci-cd-app-cs-angular-backend
docker rmi sample-auto-ci-cd-app-cs-angular-frontend

# Rebuild and restart
docker-compose up -d

# Wait for startup
sleep 20
docker-compose ps
```

---

## Testing the Application

### Backend API Test
```bash
# Health check
curl http://localhost:5001/health

# List items
curl http://localhost:5001/api/items

# OpenAPI docs (if available)
curl http://localhost:5001/openapi/v1.json
```

### Frontend Test
```bash
# Access in browser
open http://localhost:4200

# Or from CLI
curl -I http://localhost:4200
```

---

## Next Steps for Integration

To connect frontend to backend API:

1. Create an Angular service to call backend endpoints
2. Add `HttpClientModule` to imports
3. Make API calls to `http://backend-app:8080/api/items` (from container) or `http://localhost:5001/api/items` (from Mac)
4. Add error handling and loading states
5. Update docker-compose.yml if using container-to-container communication

---

**Last Updated:** 2026-06-25
**Docker Compose Version:** Without version attribute (modern Compose)
