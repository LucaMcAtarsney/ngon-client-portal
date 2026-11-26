# Client Portal

A secure, full-stack client portal that lets consultancy clients track their
engagements, exchange documents, and raise support tickets — while consultants
manage delivery from a single place.

Built to mirror a modern Azure delivery stack: **ASP.NET Core (C#)** backend,
**React + TypeScript** front end, EF Core persistence, JWT auth with role-based
access, and a GitHub Actions CI pipeline.

> Status: in active development. See the pull request history for the full
> build log — each feature was delivered on its own branch and merged via PR.

## Tech stack

| Layer      | Technology                                             |
|------------|--------------------------------------------------------|
| Backend    | ASP.NET Core 11 Web API (C#), Clean Architecture       |
| Data       | Entity Framework Core (SQLite locally, Azure SQL ready)|
| Auth       | ASP.NET Core Identity + JWT bearer tokens              |
| Frontend   | React 19 + TypeScript (Vite)                           |
| Testing    | xUnit (backend), Vitest (frontend)                     |
| CI/CD      | GitHub Actions                                         |

## Repository layout

```
client-portal/
├── backend/        ASP.NET Core solution (Domain / Application / Infrastructure / Api)
├── frontend/       React + TypeScript single-page app
├── docs/           Architecture notes and diagrams
└── .github/        CI workflows
```

## Getting started

Full setup instructions are added as the backend and frontend land. See
[`docs/`](docs/) for architecture decisions.
