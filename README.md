# Ngon Client Portal

![CI](https://github.com/LucaMcAtarsney/client-portal/actions/workflows/ci.yml/badge.svg)

A secure, full-stack client portal where consultancy clients track their
engagements, exchange documents, and raise support tickets — while consultants
manage delivery from a single place.

It is built to mirror a modern Azure delivery stack: an **ASP.NET Core (C#)**
backend following Clean Architecture, a **React + TypeScript** single-page app,
EF Core persistence, JWT auth with role-based access, and a GitHub Actions CI
pipeline.

> Every feature was delivered on its own branch and merged via pull request —
> the PR history is the build log.

## Features

- **Authentication & roles** — register/login with JWT; two roles, **Client**
  and **Consultant**, with row-level access control (clients only ever see
  their own data). Self-service account management: edit profile, change
  password, and forgot/reset password (token emailed in production; surfaced
  in-app in development).
- **Dashboard** — role-scoped KPIs, project-status breakdown and recent tickets.
- **Notifications** — an in-app bell with an unread badge; users are alerted
  when something relevant happens (a reply on your ticket, an invoice raised, a
  status change), with deep links and mark-as-read.
- **Organisations** — clients are modelled as companies with multiple contacts;
  everyone in an organisation shares visibility of its engagements, tickets and
  invoices. Consultants manage organisations and add contacts.
- **Client management** — consultants onboard and manage client accounts from a
  dedicated directory, and drill into each client's engagements.
- **Projects** — consultants create and manage engagements for clients; clients
  track status and dates.
- **Documents** — upload, list and download files per engagement, behind a
  storage abstraction that swaps local disk for Azure Blob Storage.
- **Support tickets** — raise tickets, hold a threaded conversation, and move
  them through an Open → In&nbsp;Progress → Resolved → Closed workflow.
- **Invoices** — consultants raise itemised invoices against an engagement with
  a Draft → Sent → Paid workflow (overdue derived from the due date); clients
  view their own. Each invoice has a printable / save-to-PDF sheet.
- **Local AI assist** — summarise a ticket thread, draft a consultant reply,
  suggest a ticket's priority, and generate a client-facing project digest.
  Runs on a local Qwen model via Ollama (no API keys, no data leaving the
  machine) behind an `IChatModel` abstraction that swaps to Azure OpenAI in
  production — or **any OpenAI-compatible API** (Groq, OpenAI, Azure OpenAI) by
  config, so the hosted demo can run AI for free on Groq. The UI degrades
  gracefully when no model is available.
- **Ask ngon** — a floating in-app assistant that answers questions about using
  the portal *and* about your own data (grounded in a role-scoped snapshot of
  your projects, tickets, invoices and clients), streamed from the local model.

## Tech stack

| Layer    | Technology                                               |
|----------|----------------------------------------------------------|
| Backend  | ASP.NET Core 11 Web API (C#), Clean Architecture         |
| Data     | Entity Framework Core — SQLite locally, Azure SQL-ready  |
| Auth     | ASP.NET Core Identity + JWT bearer tokens                |
| AI       | Local Qwen via Ollama, or any OpenAI-compatible API (Groq/OpenAI) |
| Frontend | React 19 + TypeScript (Vite), React Router               |
| Lists    | Server-side pagination, search and status filtering       |
| Testing  | xUnit — unit + full-pipeline integration tests (~84% line coverage) |
| CI       | GitHub Actions                                           |

See [`docs/architecture.md`](docs/architecture.md) for the design and the
reasoning behind it, and [`docs/deployment.md`](docs/deployment.md) for deploying
the backend to Render and the frontend to Vercel.

## Repository layout

```
client-portal/
├── backend/        ASP.NET Core solution (Domain / Application / Infrastructure / Api)
│   ├── src/
│   └── tests/      xUnit test project
├── frontend/       React + TypeScript single-page app
├── docs/           Architecture notes and diagrams
└── .github/        CI workflow
```

## Getting started

### Prerequisites

- [.NET SDK 11](https://dotnet.microsoft.com/download)
- [Node.js 20+](https://nodejs.org/)

### 1. Run the backend

```bash
cd backend
dotnet run --project src/ClientPortal.Api
```

The API starts on <http://localhost:5080>. In the `Development` environment it
automatically applies migrations and seeds demo data, and serves interactive API
docs at <http://localhost:5080/swagger>.

### 2. Run the frontend

```bash
cd frontend
npm install
npm run dev
```

The app starts on <http://localhost:5173> and proxies API calls to the backend.

### 3. (Optional) Enable local AI

The AI features use a local model via [Ollama](https://ollama.com). Without it
the app runs fine — the AI controls simply show as offline.

```bash
ollama serve           # start the local model server
ollama pull qwen2.5:3b
```

The backend auto-detects Ollama at `http://localhost:11434`; the model tag is
configurable under the `Ai` section of `appsettings.json`.

### Demo accounts

Both use the password `Passw0rd!`:

| Role       | Email                           |
|------------|---------------------------------|
| Consultant | `consultant@ngon.co.uk`         |
| Client     | `client@acme.com`               |

Or register a new Client account from the login screen.

## Running the tests

```bash
cd backend
dotnet test
```

Two suites run:

- **`ClientPortal.Tests`** — fast unit tests of the domain and application
  services (against in-memory SQLite).
- **`ClientPortal.IntegrationTests`** — boot the real API in-process with
  `WebApplicationFactory` and drive it over HTTP, exercising the full pipeline:
  authentication, role + row-level authorization, input validation and rate
  limiting. CI collects coverage and prints a summary (~84% line coverage).

## Configuration

Backend settings live in `backend/src/ClientPortal.Api/appsettings.json`:

- `ConnectionStrings:DefaultConnection` — defaults to a local SQLite file; point
  it at Azure SQL for production.
- `Jwt` — issuer/audience/signing key. The committed key is a **dev-only**
  placeholder; override it via environment variables or Azure Key Vault in
  production.
- `FileStorage:LocalPath` — where uploads are stored in development.
- `Ai` — `Endpoint`, `Model` and `MaxTokens` for the local Ollama backend.
- `RateLimit` — `AiPerMinute` (per-user throttle on the AI endpoints) and
  `AuthPerMinute` (per-IP throttle on login/register). Rejections return `429`
  with a `Retry-After` header. The AI chat endpoint also caps conversation
  length/size before the model is invoked.

The frontend reads an optional `VITE_API_URL` (defaults to same-origin, which
the dev proxy handles).
