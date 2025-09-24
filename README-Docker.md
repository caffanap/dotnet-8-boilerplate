# Contact API - Docker Deployment Guide

## 🐳 Docker Setup untuk Linux ARM

Aplikasi ini telah dikonfigurasi untuk deployment di environment Linux ARM dengan Docker dan Docker Compose.

## 📋 Prerequisites

- Docker Engine 20.10+
- Docker Compose v2.0+
- Linux ARM64 (Apple Silicon, AWS Graviton, dll.)
- Minimal 2GB RAM
- Minimal 5GB disk space

## 🚀 Quick Start

### 1. Clone dan Setup
```bash
git clone <your-repo>
cd contact
cp .env.template .env
```

### 2. Update Environment Variables
Edit file `.env` dan sesuaikan password dan konfigurasi:
```bash
# Contoh konfigurasi production
POSTGRES_PASSWORD=your_super_secure_password_123!
REDIS_PASSWORD=your_redis_password_456!
JWT_SECRET=your-super-secret-jwt-key-minimum-32-characters-long-789!
```

### 3. Build dan Run
```bash
# Build Docker image
./build-docker.sh

# Start semua services
docker-compose up -d
```

### 4. Verify Deployment
```bash
# Check health
curl http://localhost:8080/health

# Check logs
docker-compose logs -f contact-api
```

## 🔧 Configuration

### Services yang Running:
- **contact-api**: .NET 8 Web API (Port 8080)
- **postgres**: PostgreSQL 16 Database (Port 5432)
- **redis**: Redis 7 Cache (Port 6379)

### Environment Files:
- **Production**: `docker-compose.yml`
- **Development**: `docker-compose.dev.yml`

## 📊 Monitoring dan Health Checks

### Health Check Endpoints:
- **Basic Health**: `GET /health`
- **Detailed Status**: Includes database, Redis, dan memory checks

### Performance Monitoring:
```bash
# Resource usage
docker stats

# Logs monitoring
docker-compose logs -f --tail=100

# Database status
docker exec -it contact-postgres pg_isready
```

## 🔒 Security Features

1. **Built-in ASP.NET Security**:
   - CORS configuration
   - JWT Authentication
   - HTTPS redirect (production)

2. **Non-root User**: App runs as `appuser`

3. **Network Isolation**: Internal Docker network

4. **Environment Isolation**: Secrets via environment variables

## 🛠 Development Mode

Untuk development dengan database lokal:

```bash
# Start only database dan Redis
docker-compose -f docker-compose.dev.yml up -d

# Update connection strings ke localhost:5433 dan localhost:6380
dotnet run
```

## 📦 Production Deployment

### 1. Server Setup
```bash
# Install Docker
curl -fsSL https://get.docker.com | sh
sudo usermod -aG docker $USER

# Install Docker Compose
sudo apt-get update
sudo apt-get install docker-compose-plugin
```

### 2. Deploy
```bash
# Copy files ke server
scp -r . user@server:/opt/contact-api/

# SSH ke server
ssh user@server

cd /opt/contact-api
cp .env.template .env
# Edit .env dengan konfigurasi production

# Deploy
./build-docker.sh
docker-compose up -d
```

### 3. SSL Configuration (Optional)
Untuk HTTPS, update environment variables di aplikasi:
```bash
# Di .env
ASPNETCORE_URLS=https://+:8443;http://+:8080
ASPNETCORE_Kestrel__Certificates__Default__Path=/app/ssl/cert.pfx
ASPNETCORE_Kestrel__Certificates__Default__Password=your_cert_password

# Update port mapping di docker-compose.yml
ports:
  - "8080:8080"
  - "8443:8443"
```

## 🔄 Backup dan Restore

### Database Backup:
```bash
# Backup
docker exec -t contact-postgres pg_dump -U postgres contactdb > backup.sql

# Restore
docker exec -i contact-postgres psql -U postgres contactdb < backup.sql
```

### Redis Backup:
```bash
# Create snapshot
docker exec contact-redis redis-cli BGSAVE

# Copy backup file
docker cp contact-redis:/data/dump.rdb ./redis-backup.rdb
```

## 🐛 Troubleshooting

### Common Issues:

1. **Port Already in Use**:
   ```bash
   sudo lsof -i :8080
   sudo kill -9 <PID>
   ```

2. **Database Connection Issues**:
   ```bash
   docker-compose logs postgres
   docker exec -it contact-postgres psql -U postgres
   ```

3. **Redis Connection Issues**:
   ```bash
   docker-compose logs redis
   docker exec -it contact-redis redis-cli
   ```

4. **Check Application Logs**:
   ```bash
   docker-compose logs -f contact-api
   ```

## 📈 Scaling

Untuk horizontal scaling:
```yaml
# Dalam docker-compose.yml
contact-api:
  deploy:
    replicas: 3
```

## 🔧 Useful Commands

```bash
# Stop semua services
docker-compose down

# Restart service tertentu
docker-compose restart contact-api

# Update service
docker-compose pull
docker-compose up -d

# Clean up
docker system prune -a
```

## 📝 API Endpoints

Setelah deployment, API tersedia di:
- **Health Check**: `http://localhost:8080/health`
- **API Documentation**: `http://localhost:8080/swagger`
- **Base API**: `http://localhost:8080/api/`

### Main Endpoints:
- `POST /api/auth/register` - User registration
- `POST /api/auth/login` - User login
- `GET /api/user/profile` - Get user profile
- `PUT /api/user/profile` - Update user profile
- `GET /api/carriers` - Get carrier history