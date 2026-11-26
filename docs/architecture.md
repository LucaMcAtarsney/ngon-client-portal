# Architecture

This document explains how the Ngon Client Portal is put together and the
reasoning behind the main decisions.

## Goals

- A realistic, secure multi-tenant-style portal: clients see only their own
  data, consultants manage delivery across every client.
- A codebase that maps cleanly onto a modern **Azure + C# + React/TypeScript**
  delivery stack, so it can be deployed and extended without rework.
- Testable business logic and an automated pipeline, reflecting a DevOps-first
  way of working.

## High-level shape

```mermaid
flowchart LR
    subgraph Browser
        SPA[React + TypeScript SPA]
    end
    subgraph Azure App Service / Kestrel
        API[ASP.NET Core Web API]
    end
    DB[(SQL / SQLite)]
    BLOB[(Blob / Local disk)]

    SPA -- "JWT bearer, JSON" --> API
    API -- EF Core --> DB
    API -- IFileStorage --> BLOB
```

The React app is a pure client that talks to the API over HTTPS with a JWT
bearer token. In development the Vite dev server proxies `/api` to the backend
so the SPA uses same-origin URLs (no CORS friction); in production the same
`VITE_API_URL` switch points it at the deployed API.

## Backend — Clean Architecture

The solution is split into four projects enforcing the dependency rule (arrows
point inwards; inner layers know nothing of outer ones):

```
ClientPortal.Api            → controllers, auth wiring, Swagger, composition
        │
ClientPortal.Infrastructure → EF Core, Identity, JWT, file storage, services
        │
ClientPortal.Application    → DTOs, service interfaces (use-case contracts)
        │
ClientPortal.Domain         → entities, enums, roles (pure, no dependencies)
```

- **Domain** holds the entities (`Project`, `Document`, `SupportTicket`,
  `TicketComment`) and is dependency-free.
- **Application** defines DTOs and service contracts (`IProjectService`,
  `ITicketService`, `IDocumentService`, `IDashboardService`, `ITokenService`,
  `IFileStorage`). Controllers depend on these abstractions, never on EF Core.
- **Infrastructure** implements the contracts with EF Core, ASP.NET Identity,
  JWT issuance and a file-storage provider.
- **Api** is the thin composition root: it wires everything up, configures
  authentication/authorisation, and exposes controllers.

Why: business logic is isolated from frameworks, so services are unit-testable
against an in-memory SQLite database and infrastructure choices (database, blob
provider) can change without touching use-cases.

## Data model

```mermaid
erDiagram
    ApplicationUser ||--o{ Project : owns
    Project ||--o{ Document : has
    Project ||--o{ SupportTicket : has
    SupportTicket ||--o{ TicketComment : has

    Project {
        guid Id
        string Name
        enum Status
        string ClientUserId
        date StartDate
        date TargetEndDate
    }
    SupportTicket {
        guid Id
        string Title
        enum Status
        enum Priority
        string CreatedByUserId
    }
```

Enums (`ProjectStatus`, `TicketStatus`, `TicketPriority`) are persisted **as
strings** so the raw tables stay human-readable.

## Authentication & authorisation

- ASP.NET Core **Identity** manages users, password hashing and roles.
- Login/registration return a signed **JWT** (`ITokenService`) carrying the
  user id, email and role claims.
- Two roles: **Client** and **Consultant**. Registration self-serves a Client
  account; a seeded Consultant manages delivery.
- Controllers enforce coarse access with `[Authorize(Roles = ...)]`; services
  enforce **row-level** access — every query is filtered so a client can only
  ever reach their own projects, documents and tickets. This is covered by
  tests (e.g. "a client cannot read another client's project").

## File storage abstraction

Documents store only a `StorageKey`; the bytes live behind `IFileStorage`.
`LocalFileStorage` (GUID-named files, path-traversal guarded) is used in
development. Swapping to Azure Blob Storage in production means adding one
`AzureBlobFileStorage` implementation and a DI line — no application changes.

## Local AI

AI features (ticket summaries, draft replies, suggested priorities, project
digests) sit behind two layers:

- **`IChatModel`** (application) — a low-level chat abstraction with one-shot and
  streaming completions. The only implementation here is `OllamaChatModel`,
  which talks to a local [Ollama](https://ollama.com) server running a small
  Qwen model. In production this is the single seam you swap for an Azure OpenAI
  implementation — nothing else changes.
- **`IAiAssistant`** (application) — the feature layer. It gathers domain context
  (a ticket thread, a project's data), **enforces the same row-level access
  rules** as the rest of the app, builds the prompt, and returns a streamed
  response.

The API streams tokens to the browser as `text/plain`, which the SPA renders
incrementally into a terminal-style panel. If Ollama isn't running, the status
probe reports unavailable and the UI hides the AI controls — the portal works
exactly as before. No data leaves the machine.

## Testing

`ClientPortal.Tests` (xUnit) covers domain defaults, JWT claim mapping, and the
application services against an **in-memory SQLite** database (which exercises
the real EF configuration — it even caught a provider-specific `ORDER BY`
limitation before runtime).

## CI/CD

`.github/workflows/ci.yml` runs on every push/PR to `main`:

- **Backend** — restore, Release build, `dotnet test`.
- **Frontend** — `npm ci`, lint, Vite build.

## Mapping to the Azure stack

| Portal piece              | Azure production equivalent         |
|---------------------------|-------------------------------------|
| Kestrel-hosted Web API    | Azure App Service / Container Apps   |
| SQLite via EF Core        | Azure SQL (change the connection string) |
| `LocalFileStorage`        | Azure Blob Storage (`IFileStorage`)  |
| JWT signing key in config | Azure Key Vault / app settings       |
| Local Ollama + Qwen       | Azure OpenAI (swap `IChatModel`)     |
| GitHub Actions            | Azure DevOps Pipelines or the same   |
