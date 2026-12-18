# BizPilot AI

> **Your Business. Your AI. Your Growth.**  
> Multi-tenant AI-powered F-commerce automation platform for Bangladesh — built with **ASP.NET Core (.NET 10 LTS)**, **Angular 20 + Tailwind CSS v4**, **PostgreSQL**, **SignalR**, and **Azure OpenAI (`gpt-5-mini`)**.

---

## Architecture Overview

BizPilot AI follows a **Multi-Tenant Modular Monolith + Clean Architecture** design:

```text
BizPilotAI/
├── src/
│   ├── BizPilotAI.Domain/          # Core entities, ITenantEntity, enums, RBAC constants
│   ├── BizPilotAI.Contracts/       # REST API request/response DTOs & SignalR events
│   ├── BizPilotAI.Application/     # 14 business modules (Auth, Tenancy, Integrations, Messaging, Inbox, AI, Knowledge, Catalog, CRM, Orders, Marketing, Publishing, Analytics)
│   ├── BizPilotAI.Infrastructure/  # EF Core PostgreSQL + RLS interceptor, Azure OpenAI gpt-5-mini provider, Meta Graph API client, AES-256-GCM token encryption
│   ├── BizPilotAI.Api/             # ASP.NET Core REST API (/api/v1/*) + SignalR /hubs/inbox + Scalar OpenAPI docs
│   └── BizPilotAI.Worker/          # Standalone background worker for webhook & scheduled publishing processing
├── frontend/
│   └── bizpilot-ai-web/            # Angular 20 + Tailwind CSS v4 + SignalR SaaS dashboard
├── tests/
│   ├── BizPilotAI.UnitTests/
│   ├── BizPilotAI.IntegrationTests/
│   └── BizPilotAI.ArchitectureTests/
└── docker/
    ├── docker-compose.yml
    └── postgres/                   # Extensions + PostgreSQL Row-Level Security (RLS) SQL policies
```

---

## Quick Start (Local Development — PostgreSQL 18 + .NET 10 + Angular 20)

### 1. Configure PostgreSQL & Azure OpenAI (`gpt-5-mini`)

Create the local PostgreSQL database `bizpilot_ai` (if not already created):

```powershell
& "C:\Program Files\PostgreSQL\18\bin\psql.exe" -U postgres -c "CREATE DATABASE bizpilot_ai;"
```

Update `src/BizPilotAI.Api/appsettings.json` (or set environment variables / user secrets) with your PostgreSQL password and your **Azure OpenAI `gpt-5-mini`** deployment details:

```json
"ConnectionStrings": {
  "DefaultConnection": "Host=localhost;Port=5432;Database=bizpilot_ai;Username=postgres;Password=YOUR_PG_PASSWORD"
},
"AzureOpenAI": {
  "Endpoint": "https://YOUR-RESOURCE-NAME.openai.azure.com/",
  "ApiKey": "YOUR_AZURE_OPENAI_API_KEY",
  "ChatDeployment": "gpt-5-mini",
  "EmbeddingDeployment": "text-embedding-3-small",
  "ApiVersion": "2025-01-01-preview",
  "UseMockWhenUnconfigured": true
}
```

> **Note:** When `AzureOpenAI:Endpoint`/`ApiKey` are left as placeholders and `UseMockWhenUnconfigured` is `true`, BizPilot AI uses a built-in local simulator that executes real tool calls against your PostgreSQL catalog so you can test end-to-end immediately. As soon as you supply your real Azure OpenAI `Endpoint` and `ApiKey`, all AI replies and marketing studio generations run live on your Azure `gpt-5-mini` deployment (using `max_completion_tokens` and native function/tool calling).

### 2. Run the .NET 10 API (Auto-Migrates & Seeds Demo Data)

```powershell
dotnet run --project src/BizPilotAI.Api
```

- API runs at: `http://localhost:5080`
- Interactive API docs (Scalar): `http://localhost:5080/scalar/v1`
- SignalR Hub: `http://localhost:5080/hubs/inbox`
- Health check: `http://localhost:5080/health`

*(Optional Defense-in-Depth)* Apply PostgreSQL Row-Level Security policies after migrations:

```powershell
& "C:\Program Files\PostgreSQL\18\bin\psql.exe" -U postgres -d bizpilot_ai -f docker/postgres/02-rls-policies.sql
```

### 3. Run the Angular 20 Frontend

```powershell
cd frontend/bizpilot-ai-web
npm start
```

Open `http://localhost:4200` and click **Use Demo Owner** (`owner@bizpilot.ai` / `Demo@12345`) to sign in to the seeded **Dhaka Style House** workspace!

---

## Running with Docker Compose

```powershell
cp .env.example .env
# Edit .env with your Azure OpenAI gpt-5-mini & Meta credentials
docker compose -f docker/docker-compose.yml up --build
```

---

## Running Automated Tests

```powershell
dotnet test BizPilotAI.slnx
```

Covers:
- **Unit Tests:** AES-256-GCM token encryption, PBKDF2 password hashing, Bangladesh mobile normalization (`+8801...`), Meta `X-Hub-Signature-256` constant-time HMAC validation, EF Core global tenant query filters.
- **Architecture Tests:** Enforces Clean Architecture module dependency boundaries.
- **Integration Tests:** Full HTTP pipeline — Multi-tenant isolation (Tenant B cannot access Tenant A's products), Messenger webhook ingestion -> AI Sales Assistant live stock lookup -> Human Takeover -> Order creation with stock deduction -> AI Marketing Studio generation.
