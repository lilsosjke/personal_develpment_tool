# Setup and Deployment Guide

## Overview

This guide provides comprehensive instructions for setting up, configuring, and deploying the Weekly Assessment Chatbot system in development, staging, and production environments.

## Prerequisites

### System Requirements

- **.NET 9.0 SDK** or later
- **PostgreSQL 13+** database server
- **Redis 6+** (optional, for distributed caching)
- **Node.js 18+** (for frontend development)
- **Docker** (optional, for containerized deployment)

### Development Tools

- **Visual Studio 2022** or **VS Code** with C# extension
- **pgAdmin** or similar PostgreSQL management tool
- **Postman** or similar API testing tool
- **Git** for version control

## Local Development Setup

### 1. Clone Repository

```bash
git clone https://github.com/your-org/personal-development-tool.git
cd personal-development-tool
```

### 2. Database Setup

#### Install PostgreSQL

**Windows (using Chocolatey):**

```powershell
choco install postgresql
```

**macOS (using Homebrew):**

```bash
brew install postgresql
brew services start postgresql
```

**Ubuntu/Debian:**

```bash
sudo apt update
sudo apt install postgresql postgresql-contrib
sudo systemctl start postgresql
sudo systemctl enable postgresql
```

#### Create Database

```sql
-- Connect to PostgreSQL as superuser
sudo -u postgres psql

-- Create database and user
CREATE DATABASE personaldevdb;
CREATE USER personaldevuser WITH ENCRYPTED PASSWORD 'your_password_here';
GRANT ALL PRIVILEGES ON DATABASE personaldevdb TO personaldevuser;

-- Grant schema permissions
\c personaldevdb
GRANT ALL ON SCHEMA public TO personaldevuser;
GRANT ALL PRIVILEGES ON ALL TABLES IN SCHEMA public TO personaldevuser;
GRANT ALL PRIVILEGES ON ALL SEQUENCES IN SCHEMA public TO personaldevuser;

\q
```

### 3. Configuration

#### Update Connection String

Create or update `src/Web.Api/appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "Database": "Host=localhost;Database=personaldevdb;Username=personaldevuser;Password=your_password_here"
  },
  "Jwt": {
    "Secret": "your-super-secret-jwt-key-that-is-at-least-32-characters-long",
    "Issuer": "PersonalDevTool",
    "Audience": "PersonalDevTool",
    "ExpirationMinutes": 60
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore": "Information"
    }
  },
  "Assessment": {
    "ExpirationDays": 14,
    "MaxMessagesPerAssessment": 50,
    "DefaultWeeksBack": 12
  },
  "AI": {
    "CacheExpirationHours": 24,
    "ConfidenceThreshold": 0.7,
    "MaxThemes": 5
  },
  "Performance": {
    "Caching": {
      "DefaultExpirationMinutes": 15,
      "SizeLimit": 1000
    },
    "Compression": {
      "Enabled": true,
      "Level": "Fastest",
      "MinimumSizeBytes": 1024
    }
  }
}
```

### 4. Install Dependencies

```bash
# Restore NuGet packages
dotnet restore

# Install Entity Framework tools (if not already installed)
dotnet tool install --global dotnet-ef
```

### 5. Database Migration

```bash
# Navigate to the Web.Api project
cd src/Web.Api

# Run database migrations
dotnet ef database update --project ../Infrastructure

# Verify migration success
dotnet ef migrations list --project ../Infrastructure
```

### 6. Run the Application

```bash
# Run from Web.Api directory
dotnet run

# Or run with hot reload
dotnet watch run
```

The application will be available at:

- **HTTP**: `http://localhost:5000`
- **HTTPS**: `https://localhost:5001`
- **Swagger UI**: `https://localhost:5001/swagger`

### 7. Verify Installation

#### Health Check

```bash
curl https://localhost:5001/health
```

Expected response:

```json
{
  "status": "Healthy",
  "checks": {
    "database": "Healthy",
    "cache": "Healthy"
  }
}
```

#### Create Test User

```bash
curl -X POST https://localhost:5001/users/register \
  -H "Content-Type: application/json" \
  -d '{
    "email": "test@example.com",
    "password": "TestPassword123!",
    "firstName": "Test",
    "lastName": "User"
  }'
```

## Environment Configuration

### Development Environment

#### appsettings.Development.json

```json
{
  "ConnectionStrings": {
    "Database": "Host=localhost;Database=personaldevdb_dev;Username=dev_user;Password=dev_password"
  },
  "Jwt": {
    "Secret": "development-jwt-secret-key-32-chars-min",
    "ExpirationMinutes": 120
  },
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "Microsoft.EntityFrameworkCore": "Information"
    }
  },
  "Assessment": {
    "ExpirationDays": 7,
    "MaxMessagesPerAssessment": 100
  }
}
```

### Staging Environment

#### appsettings.Staging.json

```json
{
  "ConnectionStrings": {
    "Database": "Host=staging-db.example.com;Database=personaldevdb_staging;Username=staging_user;Password=${DB_PASSWORD}"
  },
  "Jwt": {
    "Secret": "${JWT_SECRET}",
    "ExpirationMinutes": 60
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "Assessment": {
    "ExpirationDays": 14,
    "MaxMessagesPerAssessment": 50
  }
}
```

### Production Environment

#### appsettings.Production.json

```json
{
  "ConnectionStrings": {
    "Database": "${DATABASE_URL}"
  },
  "Jwt": {
    "Secret": "${JWT_SECRET}",
    "Issuer": "${JWT_ISSUER}",
    "Audience": "${JWT_AUDIENCE}",
    "ExpirationMinutes": 60
  },
  "Logging": {
    "LogLevel": {
      "Default": "Warning",
      "PersonalDevTool": "Information"
    }
  },
  "Assessment": {
    "ExpirationDays": 14,
    "MaxMessagesPerAssessment": 50
  },
  "Performance": {
    "Caching": {
      "DefaultExpirationMinutes": 15,
      "SizeLimit": 5000
    }
  }
}
```

## Environment Variables

### Required Variables

```bash
# Database
DATABASE_URL=postgresql://user:password@host:5432/database
DB_HOST=localhost
DB_PORT=5432
DB_NAME=personaldevdb
DB_USER=personaldevuser
DB_PASSWORD=secure_password

# JWT Authentication
JWT_SECRET=your-super-secret-jwt-key-minimum-32-characters
JWT_ISSUER=PersonalDevTool
JWT_AUDIENCE=PersonalDevTool
JWT_EXPIRATION_MINUTES=60

# Application Settings
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=https://+:443;http://+:80

# Assessment Configuration
ASSESSMENT_EXPIRATION_DAYS=14
MAX_MESSAGES_PER_ASSESSMENT=50
DEFAULT_WEEKS_BACK=12

# AI Configuration
AI_CACHE_EXPIRATION_HOURS=24
AI_CONFIDENCE_THRESHOLD=0.7
AI_MAX_THEMES=5

# Performance Settings
ENABLE_CACHING=true
CACHE_EXPIRATION_MINUTES=15
CACHE_SIZE_LIMIT=5000
ENABLE_COMPRESSION=true
COMPRESSION_LEVEL=Fastest

# Logging
LOG_LEVEL=Information
ENABLE_STRUCTURED_LOGGING=true

# Security
ENABLE_HTTPS_REDIRECTION=true
ENABLE_HSTS=true
CORS_ORIGINS=https://app.personaldev.com,https://www.personaldev.com
```

### Optional Variables

```bash
# Redis (for distributed caching)
REDIS_CONNECTION_STRING=localhost:6379
REDIS_PASSWORD=redis_password

# External Services
SMTP_HOST=smtp.example.com
SMTP_PORT=587
SMTP_USERNAME=noreply@personaldev.com
SMTP_PASSWORD=smtp_password

# Monitoring
APPLICATION_INSIGHTS_KEY=your_app_insights_key
SENTRY_DSN=your_sentry_dsn

# Feature Flags
ENABLE_BACKGROUND_JOBS=true
ENABLE_WEBHOOKS=false
ENABLE_RATE_LIMITING=true
```

## Docker Deployment

### Dockerfile

```dockerfile
# Build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy project files
COPY ["src/Web.Api/Web.Api.csproj", "src/Web.Api/"]
COPY ["src/Application/Application.csproj", "src/Application/"]
COPY ["src/Domain/Domain.csproj", "src/Domain/"]
COPY ["src/Infrastructure/Infrastructure.csproj", "src/Infrastructure/"]
COPY ["src/SharedKernel/SharedKernel.csproj", "src/SharedKernel/"]

# Restore dependencies
RUN dotnet restore "src/Web.Api/Web.Api.csproj"

# Copy source code
COPY . .

# Build application
WORKDIR "/src/src/Web.Api"
RUN dotnet build "Web.Api.csproj" -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish "Web.Api.csproj" -c Release -o /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

# Create non-root user
RUN adduser --disabled-password --gecos '' appuser && chown -R appuser /app
USER appuser

# Copy published application
COPY --from=publish /app/publish .

# Expose ports
EXPOSE 80
EXPOSE 443

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=5s --retries=3 \
  CMD curl -f http://localhost:80/health || exit 1

ENTRYPOINT ["dotnet", "Web.Api.dll"]
```

### Docker Compose

#### docker-compose.yml

```yaml
version: "3.8"

services:
  app:
    build: .
    ports:
      - "80:80"
      - "443:443"
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - DATABASE_URL=postgresql://personaldevuser:${DB_PASSWORD}@db:5432/personaldevdb
      - JWT_SECRET=${JWT_SECRET}
      - REDIS_CONNECTION_STRING=redis:6379
    depends_on:
      - db
      - redis
    volumes:
      - ./logs:/app/logs
    restart: unless-stopped

  db:
    image: postgres:15
    environment:
      - POSTGRES_DB=personaldevdb
      - POSTGRES_USER=personaldevuser
      - POSTGRES_PASSWORD=${DB_PASSWORD}
    volumes:
      - postgres_data:/var/lib/postgresql/data
      - ./init-scripts:/docker-entrypoint-initdb.d
    ports:
      - "5432:5432"
    restart: unless-stopped

  redis:
    image: redis:7-alpine
    command: redis-server --requirepass ${REDIS_PASSWORD}
    ports:
      - "6379:6379"
    volumes:
      - redis_data:/data
    restart: unless-stopped

  nginx:
    image: nginx:alpine
    ports:
      - "80:80"
      - "443:443"
    volumes:
      - ./nginx.conf:/etc/nginx/nginx.conf
      - ./ssl:/etc/nginx/ssl
    depends_on:
      - app
    restart: unless-stopped

volumes:
  postgres_data:
  redis_data:
```

#### .env file

```bash
DB_PASSWORD=secure_database_password
JWT_SECRET=your-super-secret-jwt-key-minimum-32-characters
REDIS_PASSWORD=secure_redis_password
```

### Build and Run

```bash
# Build and start services
docker-compose up -d

# View logs
docker-compose logs -f app

# Run database migrations
docker-compose exec app dotnet ef database update

# Stop services
docker-compose down

# Stop and remove volumes
docker-compose down -v
```

## Cloud Deployment

### Azure App Service

#### Azure CLI Deployment

```bash
# Login to Azure
az login

# Create resource group
az group create --name PersonalDevTool --location "East US"

# Create App Service plan
az appservice plan create \
  --name PersonalDevToolPlan \
  --resource-group PersonalDevTool \
  --sku B1 \
  --is-linux

# Create web app
az webapp create \
  --resource-group PersonalDevTool \
  --plan PersonalDevToolPlan \
  --name personal-dev-tool-api \
  --runtime "DOTNETCORE:9.0"

# Configure app settings
az webapp config appsettings set \
  --resource-group PersonalDevTool \
  --name personal-dev-tool-api \
  --settings \
    DATABASE_URL="postgresql://user:pass@host:5432/db" \
    JWT_SECRET="your-jwt-secret" \
    ASPNETCORE_ENVIRONMENT="Production"

# Deploy application
az webapp deployment source config-zip \
  --resource-group PersonalDevTool \
  --name personal-dev-tool-api \
  --src publish.zip
```

#### Azure Database for PostgreSQL

```bash
# Create PostgreSQL server
az postgres server create \
  --resource-group PersonalDevTool \
  --name personal-dev-tool-db \
  --location "East US" \
  --admin-user personaldevadmin \
  --admin-password "SecurePassword123!" \
  --sku-name GP_Gen5_2

# Create database
az postgres db create \
  --resource-group PersonalDevTool \
  --server-name personal-dev-tool-db \
  --name personaldevdb

# Configure firewall
az postgres server firewall-rule create \
  --resource-group PersonalDevTool \
  --server personal-dev-tool-db \
  --name AllowAzureServices \
  --start-ip-address 0.0.0.0 \
  --end-ip-address 0.0.0.0
```

### AWS Elastic Beanstalk

#### Deployment Package

Create `aws-windows-deployment-manifest.json`:

```json
{
  "manifestVersion": 1,
  "deployments": {
    "aspNetCoreWeb": [
      {
        "name": "PersonalDevTool",
        "parameters": {
          "appBundle": "site.zip",
          "iisPath": "/",
          "iisWebSite": "Default Web Site"
        }
      }
    ]
  }
}
```

#### EB CLI Deployment

```bash
# Initialize EB application
eb init personal-dev-tool --platform "64bit Amazon Linux 2 v2.2.0 running .NET Core" --region us-east-1

# Create environment
eb create production --database.engine postgres --database.username personaldevuser

# Set environment variables
eb setenv \
  ASPNETCORE_ENVIRONMENT=Production \
  JWT_SECRET="your-jwt-secret" \
  AI_CACHE_EXPIRATION_HOURS=24

# Deploy application
eb deploy
```

### Google Cloud Platform

#### Cloud Run Deployment

```bash
# Build and push container
gcloud builds submit --tag gcr.io/PROJECT_ID/personal-dev-tool

# Deploy to Cloud Run
gcloud run deploy personal-dev-tool \
  --image gcr.io/PROJECT_ID/personal-dev-tool \
  --platform managed \
  --region us-central1 \
  --allow-unauthenticated \
  --set-env-vars DATABASE_URL="postgresql://user:pass@host:5432/db" \
  --set-env-vars JWT_SECRET="your-jwt-secret"
```

## Database Management

### Migrations

#### Create Migration

```bash
# Navigate to Infrastructure project
cd src/Infrastructure

# Add new migration
dotnet ef migrations add MigrationName --startup-project ../Web.Api

# Update database
dotnet ef database update --startup-project ../Web.Api
```

#### Production Migration

```bash
# Generate SQL script for production
dotnet ef migrations script --startup-project ../Web.Api --output migration.sql

# Apply in production (review script first!)
psql -h production-host -U username -d database -f migration.sql
```

### Backup and Restore

#### Backup Database

```bash
# Create backup
pg_dump -h localhost -U personaldevuser -d personaldevdb > backup.sql

# Compressed backup
pg_dump -h localhost -U personaldevuser -d personaldevdb | gzip > backup.sql.gz
```

#### Restore Database

```bash
# Restore from backup
psql -h localhost -U personaldevuser -d personaldevdb < backup.sql

# Restore compressed backup
gunzip -c backup.sql.gz | psql -h localhost -U personaldevuser -d personaldevdb
```

## Monitoring and Logging

### Application Insights (Azure)

#### Configuration

```json
{
  "ApplicationInsights": {
    "ConnectionString": "InstrumentationKey=your-key;IngestionEndpoint=https://eastus-8.in.applicationinsights.azure.com/"
  },
  "Logging": {
    "ApplicationInsights": {
      "LogLevel": {
        "Default": "Information"
      }
    }
  }
}
```

#### Startup Configuration

```csharp
// Program.cs
builder.Services.AddApplicationInsightsTelemetry();
```

### Serilog Configuration

#### appsettings.json

```json
{
  "Serilog": {
    "Using": ["Serilog.Sinks.Console", "Serilog.Sinks.File"],
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning",
        "System": "Warning"
      }
    },
    "WriteTo": [
      {
        "Name": "Console",
        "Args": {
          "outputTemplate": "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}"
        }
      },
      {
        "Name": "File",
        "Args": {
          "path": "logs/app-.log",
          "rollingInterval": "Day",
          "retainedFileCountLimit": 30,
          "outputTemplate": "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}"
        }
      }
    ]
  }
}
```

### Health Checks

#### Startup Configuration

```csharp
// Program.cs
builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("Database"))
    .AddMemoryHealthCheck("memory")
    .AddCheck<CustomHealthCheck>("custom");

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});
```

## Security Configuration

### HTTPS Configuration

#### Development Certificate

```bash
# Trust development certificate
dotnet dev-certs https --trust

# Generate certificate for specific domain
dotnet dev-certs https --export-path ./https/aspnetapp.pfx --password password
```

#### Production Certificate

```csharp
// Program.cs
builder.Services.Configure<HttpsRedirectionOptions>(options =>
{
    options.RedirectStatusCode = StatusCodes.Status307TemporaryRedirect;
    options.HttpsPort = 443;
});

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}
```

### CORS Configuration

```csharp
// Program.cs
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowedOrigins", policy =>
    {
        policy.WithOrigins(
            "https://app.personaldev.com",
            "https://www.personaldev.com"
        )
        .AllowAnyMethod()
        .AllowAnyHeader()
        .AllowCredentials();
    });
});

app.UseCors("AllowedOrigins");
```

### Rate Limiting

```csharp
// Program.cs
builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("AssessmentPolicy", limiterOptions =>
    {
        limiterOptions.PermitLimit = 10;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
    });
});

app.UseRateLimiter();
```

## Performance Tuning

### Database Optimization

#### Connection Pooling

```json
{
  "ConnectionStrings": {
    "Database": "Host=localhost;Database=personaldevdb;Username=user;Password=pass;Pooling=true;MinPoolSize=5;MaxPoolSize=100;ConnectionLifetime=300"
  }
}
```

#### Query Optimization

```csharp
// Use compiled queries for frequently executed queries
private static readonly Func<ApplicationDbContext, Guid, Task<WeeklyAssessment?>> GetAssessmentById =
    EF.CompileAsyncQuery((ApplicationDbContext context, Guid id) =>
        context.WeeklyAssessments
            .Include(a => a.Messages)
            .Include(a => a.Analysis)
            .FirstOrDefault(a => a.Id == id));
```

### Caching Configuration

#### Memory Cache

```csharp
// Program.cs
builder.Services.AddMemoryCache(options =>
{
    options.SizeLimit = 1000;
    options.CompactionPercentage = 0.25;
});
```

#### Redis Cache

```csharp
// Program.cs
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration.GetConnectionString("Redis");
    options.InstanceName = "PersonalDevTool";
});
```

## Troubleshooting

### Common Issues

#### Database Connection Issues

```bash
# Test database connection
psql -h localhost -U personaldevuser -d personaldevdb -c "SELECT version();"

# Check connection string format
# Correct: Host=localhost;Database=db;Username=user;Password=pass
# Incorrect: Server=localhost;Database=db;User Id=user;Password=pass
```

#### Migration Issues

```bash
# Reset migrations (development only)
dotnet ef database drop --startup-project ../Web.Api
dotnet ef database update --startup-project ../Web.Api

# Check migration status
dotnet ef migrations list --startup-project ../Web.Api
```

#### JWT Issues

```bash
# Verify JWT secret length (minimum 32 characters)
echo "your-jwt-secret" | wc -c

# Test JWT generation
curl -X POST https://localhost:5001/users/login \
  -H "Content-Type: application/json" \
  -d '{"email":"test@example.com","password":"TestPassword123!"}'
```

### Debugging

#### Enable Detailed Logging

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "Microsoft.EntityFrameworkCore": "Information",
      "Microsoft.AspNetCore": "Information"
    }
  }
}
```

#### Performance Profiling

```csharp
// Add performance monitoring
app.UseMiddleware<PerformanceMonitoringMiddleware>();

// Enable detailed EF logging
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseNpgsql(connectionString)
           .EnableSensitiveDataLogging()
           .EnableDetailedErrors()
           .LogTo(Console.WriteLine, LogLevel.Information);
});
```

## Maintenance

### Regular Tasks

1. **Database Maintenance**

   - Weekly database backups
   - Monthly index optimization
   - Quarterly cleanup of old data

2. **Security Updates**

   - Monthly dependency updates
   - Quarterly security reviews
   - Annual penetration testing

3. **Performance Monitoring**
   - Daily performance metrics review
   - Weekly capacity planning
   - Monthly optimization reviews

### Backup Strategy

```bash
#!/bin/bash
# backup.sh - Daily backup script

DATE=$(date +%Y%m%d_%H%M%S)
BACKUP_DIR="/backups"
DB_NAME="personaldevdb"

# Create backup
pg_dump -h $DB_HOST -U $DB_USER $DB_NAME | gzip > $BACKUP_DIR/backup_$DATE.sql.gz

# Cleanup old backups (keep 30 days)
find $BACKUP_DIR -name "backup_*.sql.gz" -mtime +30 -delete

# Upload to cloud storage (optional)
aws s3 cp $BACKUP_DIR/backup_$DATE.sql.gz s3://your-backup-bucket/
```

This comprehensive setup and deployment guide ensures a smooth installation and deployment process across different environments while maintaining security, performance, and reliability standards.
