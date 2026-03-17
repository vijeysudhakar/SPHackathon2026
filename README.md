# 🚛 FleetDocs — Multi-Tenant Fleet Compliance Document Management

[![.NET 8](https://img.shields.io/badge/.NET-8-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Next.js 14](https://img.shields.io/badge/Next.js-14-black?logo=next.js)](https://nextjs.org/)
[![SharePoint Embedded](https://img.shields.io/badge/SharePoint-Embedded-0078D4?logo=microsoftsharepoint)](https://aka.ms/sharepoint-embedded)
[![TypeScript](https://img.shields.io/badge/TypeScript-5.x-3178C6?logo=typescript)](https://www.typescriptlang.org/)
[![Tailwind CSS](https://img.shields.io/badge/Tailwind_CSS-3.x-38B2AC?logo=tailwindcss)](https://tailwindcss.com/)

---

## 📋 Overview

**FleetDocs** is a hackathon-ready multi-tenant compliance document platform for trucking and logistics companies. It leverages **SharePoint Embedded** as the document storage backend with an **API-first architecture** designed for seamless future **Power Apps** integration.

Built for **SharePoint Hackathon 2026**, FleetDocs solves the critical challenge of fleet compliance document management—tracking expiry dates, ensuring regulatory adherence, and providing real-time visibility across multiple customer tenants.

---

## 🏗️ Architecture

| Layer | Technology | Purpose |
|-------|------------|---------|
| **Frontend** | Next.js 14 | App Router, TypeScript, SSR-ready |
| **UI** | Tailwind CSS + shadcn/ui | Consistent, accessible components |
| **Charts** | Recharts | Dashboard visualizations |
| **Backend** | .NET 8 Minimal API | RESTful API with OpenAPI |
| **ORM** | Entity Framework Core 8 | SQLite database access |
| **Doc Storage** | SharePoint Embedded | Container-per-tenant document storage |
| **Graph SDK** | Microsoft.Graph 5.x | SharePoint Embedded operations |
| **Auth** | Microsoft Entra ID | OAuth 2.0 / OpenID Connect |

### Stack Summary

- **Frontend:** Next.js 14 (App Router, TypeScript, Tailwind CSS, shadcn/ui)
- **Backend:** .NET 8 Minimal API with OpenAPI/Swagger
- **Storage:** SharePoint Embedded via Microsoft Graph API
- **Database:** SQLite (EF Core) for compliance metadata
- **Auth:** Microsoft Entra ID (configurable, demo mode available)

---

## ✨ Key Features

- **Multi-tenant customer management** — Container-per-customer isolation in SharePoint Embedded
- **Fleet truck management** — Register trucks and associate compliance documents
- **5 mandatory document types** — Vehicle Registration, Insurance, Permit/Fitness Certificate, Pollution Certificate, Driver License—with expiry tracking
- **Real-time compliance dashboard** — Charts and statistics for fleet-wide compliance status
- **AI-powered risk analysis panel** — Logic-driven insights, Copilot-ready architecture
- **Full OpenAPI spec** — Power Apps Custom Connector integration out of the box

---

## 📁 Project Structure

```
SharePoint Hackathon 2026/
├── README.md
├── backend/
│   ├── FleetDocs.sln
│   └── src/FleetDocs.Api/
│       ├── Program.cs
│       ├── Models/          (Customer, Truck, ComplianceDocument, Enums)
│       ├── DTOs/            (Request/Response DTOs)
│       ├── Data/            (DbContext, SeedData)
│       ├── Repositories/    (Generic + entity-specific repos)
│       ├── Services/        (Business logic + Graph API service)
│       ├── Endpoints/       (Minimal API endpoint groups)
│       └── Middleware/      (Tenant middleware)
├── frontend/
│   └── src/
│       ├── app/             (Next.js pages: dashboard, trucks, documents, ai)
│       ├── components/     (UI components + layout + features)
│       ├── contexts/       (Tenant context)
│       ├── lib/            (API client, utilities)
│       └── types/          (TypeScript interfaces)
└── docs/
    └── azure-architecture.md
```

---

## 🔧 Prerequisites

- **.NET 8 SDK**
- **Node.js 18+**
- **Microsoft 365 Developer Tenant** (for SharePoint Embedded)
- **Azure AD App Registration**

---

## 🚀 Quick Start

### 1️⃣ Clone & Setup

```bash
cd "SharePoint Hackathon 2026"
```

### 2️⃣ Backend Setup

```bash
cd backend/src/FleetDocs.Api
dotnet restore
dotnet ef database update   # (or the app auto-creates on first run)
dotnet run
```

Backend runs at **http://localhost:5062**  
Swagger UI at **http://localhost:5062/swagger**

### 3️⃣ Frontend Setup

```bash
cd frontend
npm install
npm run dev
```

Frontend runs at **http://localhost:3000**

---

## 🔐 Azure AD Configuration

To enable SharePoint Embedded document storage, configure Azure AD:

1. **Create App Registration** in [Azure Portal](https://portal.azure.com) → Azure Active Directory → App registrations
2. **Add API permissions:**
   - `Files.ReadWrite.All` (Delegated + Application)
   - `Sites.ReadWrite.All` (Application)
   - Grant admin consent
3. **Create a Client Secret** → Certificates & secrets → New client secret
4. **Update `appsettings.json`** in `backend/src/FleetDocs.Api/`:

   ```json
   "AzureAd": {
     "TenantId": "YOUR_TENANT_ID",
     "ClientId": "YOUR_CLIENT_ID",
     "ClientSecret": "YOUR_CLIENT_SECRET"
   },
   "SharePointEmbedded": {
     "ContainerTypeId": "YOUR_CONTAINER_TYPE_ID"
   }
   ```

5. **Register SharePoint Embedded container type** in your SharePoint admin center (see [SharePoint Embedded docs](https://aka.ms/sharepoint-embedded)).

---

## 🎮 Demo Mode

The app **works out of the box** without Azure AD configuration using **demo mode**:

- Backend auto-seeds sample data (2 customers, 5 trucks, 18 documents)
- Graph API calls return mock IDs when not configured
- All compliance and AI features work with seeded data
- Ideal for hackathon demos and local development

---

## 📡 API Documentation

All endpoints are documented in **Swagger/OpenAPI** at `/swagger` for Power Apps connector generation.

| Method | Path | Description |
|--------|------|-------------|
| `GET` | `/api/health` | Health check |
| `POST` | `/api/customers` | Create customer and provision SharePoint container |
| `GET` | `/api/customers` | List all customers with truck counts |
| `POST` | `/api/trucks` | Register a new truck |
| `GET` | `/api/trucks/{customerId}` | Get trucks by customer |
| `POST` | `/api/documents/upload` | Upload compliance document (multipart) |
| `GET` | `/api/documents/{truckId}` | Get documents by truck |
| `GET` | `/api/compliance/expiring?days=30` | Get documents expiring within N days |
| `GET` | `/api/dashboard/progress` | Get fleet compliance dashboard |
| `GET` | `/api/ai/risk-analysis` | Get AI-driven risk analysis |

**Example response** (Dashboard):

```json
{
  "totalTrucks": 5,
  "compliantTrucks": 2,
  "overallCompliancePercent": 64,
  "truckCompliance": [
    {
      "truckId": "...",
      "registrationNumber": "MH-12-AB-1234",
      "compliancePercent": 80,
      "mandatoryDocsCount": 4,
      "totalMandatoryRequired": 5
    }
  ]
}
```

---

## ⚡ Power Apps Integration

FleetDocs is built API-first for Power Platform:

1. **Export OpenAPI spec** — From Swagger: `http://localhost:5062/swagger/v1/swagger.json`
2. **Create Custom Connector** — Power Platform → Data → Custom connectors → Import from OpenAPI
3. **Use in Power Apps** — Add connector to canvas app, call endpoints
4. **Replace UI** — Optionally replace Next.js UI with a Power Apps canvas app

---

## 📊 Sample Data

| Customer | Trucks | Compliance Mix |
|----------|--------|----------------|
| **Roadway Express Logistics** | 3 | Truck 1: 4/5 docs (missing Driver License) · Truck 2: 5/5, 2 expiring soon · Truck 3: 3/5, 2 expired |
| **BlueFreight Carriers** | 2 | Truck 4: 4/5 (missing Pollution Certificate), 1 expiring soon · Truck 5: 2/5, significant gaps |

Document states: **approved**, **pending**, **expired**, **expiring soon**, **missing**

---

## 🌐 Tech Stack Table

| Layer | Technology | Purpose |
|-------|------------|---------|
| Frontend | Next.js 14 | App Router, TypeScript, SSR-ready |
| UI | Tailwind CSS + shadcn/ui | Consistent, accessible components |
| Charts | Recharts | Dashboard visualizations |
| Backend | .NET 8 Minimal API | RESTful API with OpenAPI |
| ORM | Entity Framework Core 8 | SQLite database access |
| Doc Storage | SharePoint Embedded | Container-per-tenant document storage |
| Graph SDK | Microsoft.Graph 5.x | SharePoint Embedded operations |
| Auth | Microsoft Entra ID | OAuth 2.0 / OpenID Connect |

---

## 🚢 Deployment

For production deployment on Azure, see **[docs/azure-architecture.md](docs/azure-architecture.md)** for:

- App Service configuration
- Azure SQL migration path
- Key Vault and Managed Identity
- CI/CD with GitHub Actions

---

## 📄 License

MIT
