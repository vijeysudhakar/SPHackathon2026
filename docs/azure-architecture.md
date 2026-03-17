# Azure Deployment Architecture for FleetDocs

## Overview

This document describes the recommended Azure architecture for production deployment of FleetDocs—a multi-tenant fleet compliance document management platform. The architecture is designed for scalability, security, and integration with Microsoft 365 and SharePoint Embedded.

---

## Architecture Components

### 1. Azure App Service (Backend API)

- **Runtime:** .NET 8 web app
- **Configuration:** Environment variables for `ConnectionStrings`, `AzureAd`, `SharePointEmbedded`, and `Frontend:BaseUrl`
- **Managed Identity:** Enable System-assigned Managed Identity for Graph API access (eliminates client secrets in production)
- **Scaling:** Horizontal scaling (out) for high availability and traffic spikes
- **Health Check:** `/api/health` endpoint for load balancer probes

---

### 2. Azure Static Web Apps or Azure App Service (Frontend)

**Option A: Azure Static Web Apps**
- Next.js standalone deployment via `next build` and `output: 'standalone'`
- Global CDN for static assets
- Cost-effective for static + server-side rendering workloads

**Option B: Azure App Service**
- Node.js runtime for full Next.js SSR
- Use when server-side features (e.g., API routes) are required
- Same scaling and monitoring as backend

---

### 3. Azure SQL Database (Production) / SQLite (Dev/Demo)

| Environment | Database | Notes |
|-------------|----------|-------|
| Development / Demo | SQLite | `fleetdocs.db` file, auto-created |
| Production | Azure SQL Database | Recommended for multi-tenant reliability |

**Migration path:** Use Entity Framework Core migrations to move from SQLite to Azure SQL:

```bash
dotnet ef migrations add AzureSqlMigration
dotnet ef database update
```

Update connection string in App Service configuration to Azure SQL.

---

### 4. SharePoint Embedded

- **Container Type** registered in SharePoint admin center
- **Container-per-customer** isolation for document storage
- Documents stored and retrieved via **Microsoft Graph API** (`Files.ReadWrite.All`, `Sites.ReadWrite.All`)
- No direct SharePoint site provisioning—containers are provisioned programmatically

---

### 5. Microsoft Entra ID (formerly Azure AD)

- **App Registration** for the backend API
- **OAuth 2.0** authorization code flow for user sign-in (when required)
- **Client credentials flow** for backend-to-Graph API calls (document storage)
- **Tenant-aware authorization** for multi-tenant scenarios

---

### 6. Azure Key Vault

- Store **client secrets**, **connection strings**, and other sensitive configuration
- Backend App Service uses **Managed Identity** to access Key Vault (no secrets in code)
- Reference secrets in configuration: `@Microsoft.KeyVault(SecretUri=...)`

---

### 7. Application Insights

- **Telemetry** for request tracing, exceptions, dependencies
- **Custom metrics** for compliance tracking (e.g., expiring document counts, API latency)
- **Alerts** for high error rates or SLA breaches
- Free tier adequate for demo workloads; pay-as-you-go for production

---

## Architecture Diagram (ASCII)

```
                                    ┌─────────────────────────────────────┐
                                    │    Browser / Power Apps Client       │
                                    └─────────────────┬───────────────────┘
                                                      │ HTTPS
                                                      ▼
┌─────────────────────────────────────────────────────────────────────────────────────────┐
│                                    Azure App Service                                      │
│  ┌─────────────────────────────┐          ┌─────────────────────────────────────────┐   │
│  │   Next.js Frontend          │  ──────► │   .NET 8 Backend API                    │   │
│  │   (Static Web Apps / App)   │   API    │   Minimal API + OpenAPI/Swagger         │   │
│  └─────────────────────────────┘          └──────────────────┬──────────────────────┘   │
└─────────────────────────────────────────────────────────────────────────────────────────┘
                                                      │
                      ┌───────────────────────────────┼───────────────────────────────┐
                      │                               │                               │
                      ▼                               ▼                               ▼
            ┌─────────────────────┐       ┌─────────────────────┐       ┌─────────────────────┐
            │   Azure SQL         │       │ SharePoint Embedded  │       │   Azure Key Vault   │
            │   Database          │       │ (via Microsoft Graph)│       │   (secrets/config)  │
            │   (metadata)        │       │ (container/tenant)   │       └──────────┬──────────┘
            └─────────────────────┘       └─────────────────────┘                  │
                      ▲                               ▲                             │
                      │                               │                             │
                      │                    ┌──────────┴──────────┐                  │
                      │                    │   Microsoft Entra   │◄──────────────────┘
                      │                    │   ID (OAuth 2.0)   │   Managed Identity
                      │                    └──────────┬──────────┘
                      │                               │
                      │                    ┌──────────▼──────────┐
                      └────────────────────│   Application       │
                                           │   Insights          │
                                           └────────────────────┘
```

---

## Scaling Considerations

| Component | Strategy |
|-----------|----------|
| **API tier** | Horizontal scaling (multiple instances behind load balancer); stateless design |
| **Database** | Connection pooling (EF Core default); consider read replicas for reporting |
| **Graph API** | Rate limiting and batching; implement retry with exponential backoff |
| **Containers** | Container provisioning strategy at scale; async provisioning for new customers |
| **CDN** | Static assets served via Azure CDN for low latency globally |

---

## Security

| Practice | Implementation |
|----------|----------------|
| **Managed Identity** | Backend uses System-assigned Managed Identity—no secrets in code |
| **Key Vault** | All client secrets, connection strings stored in Key Vault |
| **Network** | VNet integration for App Services; private endpoints for SQL/Key Vault |
| **CORS** | Strict CORS configuration; only allow frontend and Power Apps origins |
| **API rate limiting** | Implement rate limiting middleware for public endpoints |
| **HTTPS** | Enforce HTTPS; TLS 1.2+ only |

---

## CI/CD

Suggested **GitHub Actions** pipeline:

```yaml
# .github/workflows/deploy.yml (conceptual)
name: Deploy FleetDocs

on:
  push:
    branches: [main]

jobs:
  build-and-deploy:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4

      # Backend
      - name: Build .NET API
        run: dotnet publish backend/src/FleetDocs.Api -c Release -o ./publish-api

      - name: Deploy Backend to App Service
        uses: azure/webapps-deploy@v3
        with:
          app-name: fleetdocs-api
          publish-profile: ${{ secrets.AZURE_API_PUBLISH_PROFILE }}
          package: ./publish-api

      # Frontend
      - name: Build Next.js
        run: |
          cd frontend && npm ci && npm run build
        env:
          NEXT_PUBLIC_API_URL: ${{ vars.API_URL }}

      - name: Deploy Frontend
        # Deploy to Static Web Apps or App Service
```

**Environment-specific configuration:**
- Use GitHub Environments (dev, staging, prod)
- Inject `API_URL`, connection strings, and Key Vault references per environment

---

## Cost Estimation

Approximate **monthly costs** (US regions, as of 2025):

| Resource | Tier | Est. Monthly Cost |
|----------|------|-------------------|
| **App Service (Backend)** | B1 | ~$13 |
| **App Service (Frontend)** | B1 | ~$13 |
| **Azure SQL Database** | Basic | ~$5 |
| **SharePoint Embedded** | Per-tenant licensing | Varies by tenant |
| **Application Insights** | Free tier (5GB) | $0 for demo |
| **Key Vault** | Standard | ~$0.03 |
| **Azure Static Web Apps** | Free | $0 (alternative to App Service) |

**Total (minimal production):** ~$31–35/month  
**With Static Web Apps for frontend:** ~$18–22/month

---

## Future Enhancements

- **Azure AI Services** — Integrate Document Intelligence for real document analysis and OCR
- **Power Automate** — Flows for expiry notifications and document reminders
- **Microsoft Copilot** — Extend AI panel with Copilot for contextual insights
- **Multi-region deployment** — Azure Front Door + regional App Services for global latency
- **Azure B2C** — Customer-facing tenant authentication for self-service portals
