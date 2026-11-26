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
  their own data).
- **Dashboard** — role-scoped KPIs, project-status breakdown and recent tickets.
- **Projects** — consultants create and manage engagements for clients; clients
  track status and dates.
- **Documents** — upload, list and download files per engagement, behind a
  storage abstraction that swaps local disk for Azure Blob Storage.
- **Support tickets** — raise tickets, hold a threaded conversation, and move
  them through an Open → In&nbsp;Progress → Resolved → Closed workflow.

## Tech stack

| Layer    | Technology                                               |
|----------|----------------------------------------------------------|
| Backend  | ASP.NET Core 11 Web API (C#), Clean Architecture         |
| Data     | Entity Framework Core — SQLite locally, Azure SQL-ready  |
| Auth     | ASP.NET Core Identity + JWT bearer tokens                |
| Frontend | React 19 + TypeScript (Vite), React Router               |
| Testing  | xUnit (in-memory SQLite integration tests)               |
| CI       | GitHub Actions                                           |

See [`docs/architecture.md`](docs/architecture.md) for the design and the
reasoning behind it.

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

## Configuration

Backend settings live in `backend/src/ClientPortal.Api/appsettings.json`:

- `ConnectionStrings:DefaultConnection` — defaults to a local SQLite file; point
  it at Azure SQL for production.
- `Jwt` — issuer/audience/signing key. The committed key is a **dev-only**
  placeholder; override it via environment variables or Azure Key Vault in
  production.
- `FileStorage:LocalPath` — where uploads are stored in development.

The frontend reads an optional `VITE_API_URL` (defaults to same-origin, which
the dev proxy handles).
