# Ngon Client Portal

![CI](https://github.com/LucaMcAtarsney/client-portal/actions/workflows/ci.yml/badge.svg)

> **An experiment: how far can [Claude Code](https://claude.com/claude-code) be
> pushed on a real full-stack build, and where does it still need a human?**

This repository is a deliberate limit-test of agentic AI coding. The brief was to
build a production-shaped, secure, full-stack client portal (the kind a
consultancy would use so clients can track engagements, exchange documents and
raise support tickets while consultants manage delivery) and to do it
*agent-first*, treating Claude Code as the primary author while I set the
architecture, reviewed every change and corrected course where needed.

The point wasn't to see whether an AI could emit code. It was to find the
**boundary**: which parts of full-stack delivery an agent handles reliably, and
which parts still depend on human judgement. The findings are documented below.
They matter more than the feature list.

The stack deliberately mirrors a modern Azure delivery stack: an **ASP.NET Core
(C#)** backend in Clean Architecture, a **React + TypeScript** SPA, EF Core
persistence, JWT auth with role- and organisation-level access control, a
swappable local/cloud LLM and GitHub Actions CI.

> Every feature was delivered on its own branch and merged via pull request, so
> the commit and PR history documents the build from start to finish.

---

## The findings: where the agent excelled and where I stepped in

### Where Claude Code was strong

- **Scaffolding a layered backend fast and *consistently*.** New features landed
  inside the existing Clean Architecture seams without being told where things
  go: controllers thin, logic in the application layer, infrastructure behind
  interfaces.
- **Repetitive, error-prone integration work.** EF Core relationships,
  server-side pagination/search, seed data that doesn't break test invariants and
  **full-pipeline integration tests** that boot the real API in-process and drive
  it over HTTP.
- **Spotting latent bugs.** When the hosted AI failed, it diagnosed that the API
  was swallowing provider errors as a blank `500`, then refactored both chat
  models to throw a typed exception the controller translates into a `502` with
  the real reason ("model not found", "invalid key"). The result was a
  maintainability improvement rather than a new feature.

### Where a human was still required

- **No eyes on the running UI, the single biggest limitation.** The agent reasons
  about CSS *blind*; it cannot see the browser. Mobile responsiveness took several
  rounds of *screenshot the breakage → fix → the fix causes a new one*. One fix
  (`white-space: nowrap` to stop button labels wrapping) then overflowed the
  sidebar footer; a tablet-width horizontal-scroll bug came down to CSS grid
  needing `minmax(0, 1fr)` instead of `1fr`, which only surfaced from a screenshot
  at that exact width. **The human is the visual feedback loop.**
- **It over-trusts its first diagnosis.** A deployed AI `404` was confidently
  blamed on a "retired" model; in fact the model was listed in the docs but not
  accessible on the free API key. The correct move, querying the provider's
  `/models` endpoint for what the key can actually use, only happened after a
  push-back. **A plausible, authoritative-sounding wrong answer is still wrong;
  verify against ground truth before acting.**
- **Environment and deployment debugging.** Config precedence, env-var mapping,
  which model names an account can access: all of this lives outside the repo, on
  dashboards the agent can't see. It's good at telling you what to check; you
  still have to be the one checking.
- **Guardrails matter.** Left unconstrained it will add scope and make assumptions
  it can't verify. Explicit, persisted constraints plus reviewing every PR kept
  the build on-target.

**Net takeaway:** an agent is far more reliable on *logic* (scaffolding, tests,
refactors, plumbing) than on *judgement* (does this look right, is this diagnosis
true, does this match the deployed environment). Used this way, with the human as
architect and reviewer and the agent as a fast, consistent implementer, it
substantially accelerates delivery.

---

## What got built

The result is a functioning application covering:

- **Authentication & roles:** JWT register/login; **Client** and **Consultant**
  roles with row-level access control. Self-service profile, change password and
  forgot/reset password (token emailed in production, surfaced in-app in dev).
- **Organisations:** clients are modelled as companies with multiple contacts;
  everyone in an organisation shares visibility of its engagements, tickets and
  invoices.
- **Dashboard:** role-scoped KPIs, project-status breakdown and recent tickets.
- **Projects & documents:** consultants run engagements; files upload/download
  behind a storage abstraction that swaps local disk for Azure Blob Storage.
- **Support tickets:** threaded conversations through an Open → In&nbsp;Progress →
  Resolved → Closed workflow.
- **Invoices:** itemised, Draft → Sent → Paid (overdue derived from the due date),
  each with a printable / save-to-PDF sheet.
- **Notifications:** in-app bell with unread badge, deep links and mark-as-read.
- **Activity log:** an audit trail of what happened across the workspace.
- **Command palette:** ⌘K navigation and actions.
- **AI assist:** summarise a ticket thread, draft a consultant reply, suggest a
  ticket's priority, generate a client-facing project digest and a grounded
  **"ask ngon"** assistant answering questions about the user's own data. Runs on
  a local Qwen model via Ollama, or any OpenAI-compatible API (Groq, OpenAI,
  Azure OpenAI) by config. The hosted demo runs AI for free on Groq. Degrades
  gracefully when no model is available.
- **Responsive:** works from wide desktop down to mobile.

---

## Tech stack

| Layer    | Technology                                                         |
|----------|--------------------------------------------------------------------|
| Backend  | ASP.NET Core 11 Web API (C#), Clean Architecture                   |
| Data     | Entity Framework Core (SQLite locally, Azure SQL-ready)            |
| Auth     | ASP.NET Core Identity + JWT bearer, role + organisation-scoped     |
| AI       | Local Qwen via Ollama, or any OpenAI-compatible API (Groq/OpenAI)  |
| Frontend | React 19 + TypeScript (Vite), React Router                        |
| Lists    | Server-side pagination, search and status filtering                |
| Testing  | xUnit, 81 unit + full-pipeline integration tests, 88% line coverage |
| CI/CD    | GitHub Actions; hosted on Render (API) + Vercel (SPA)             |

See [`docs/architecture.md`](docs/architecture.md) for the design and reasoning.
See [`docs/deployment.md`](docs/deployment.md) for deploying the backend to Render
and the frontend to Vercel.

---

## How the experiment was run

The *method* is as much the point as the result:

- **Feature-branch + PR workflow throughout.** Every change isolated, merged via
  PR, gated by CI. The PR history reads as a build log.
- **Architecture fixed up front and held to.** Clean Architecture boundaries, an
  `IChatModel` seam so local/cloud AI swap by config, a storage abstraction for
  disk → Azure Blob. The agent worked *within* the seams rather than redesigning
  them.
- **Tests written alongside features**, including integration tests that exercise
  auth, authorization, validation and rate limiting end-to-end.
- **Persistent constraints** carried across sessions (naming, scope, repo hygiene)
  so the agent didn't drift.
- **Human review on every change**, especially UI (via screenshots) and
  deployment (where first diagnoses were checked against ground truth).

---

## Repository layout

```
client-portal/
├── backend/        ASP.NET Core solution (Domain / Application / Infrastructure / Api)
│   ├── src/
│   └── tests/      xUnit test projects (unit + integration)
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

The API starts on <http://localhost:5080>. In `Development` it applies migrations
and seeds demo data automatically and serves interactive docs at
<http://localhost:5080/swagger>.

### 2. Run the frontend

```bash
cd frontend
npm install
npm run dev
```

The app starts on <http://localhost:5173> and proxies API calls to the backend.

### 3. (Optional) Enable local AI

The AI features use a local model via [Ollama](https://ollama.com). Without it the
app runs fine; the AI controls simply show as offline.

```bash
ollama serve           # start the local model server
ollama pull qwen2.5:3b
```

The backend auto-detects Ollama at `http://localhost:11434`. To run against a
cloud model instead (e.g. Groq's free tier), set `Ai:Provider=openai` with an
endpoint, model and API key. See [`docs/deployment.md`](docs/deployment.md).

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

- **`ClientPortal.Tests`**: fast unit tests of the domain and application services
  (against in-memory SQLite).
- **`ClientPortal.IntegrationTests`**: boot the real API in-process with
  `WebApplicationFactory` and drive it over HTTP, exercising the full pipeline:
  authentication, role + row-level authorization, input validation and rate
  limiting. CI collects coverage (88% line coverage across 81 tests).

## Configuration

Backend settings live in `backend/src/ClientPortal.Api/appsettings.json`:

- `ConnectionStrings:DefaultConnection`: defaults to a local SQLite file; point it
  at Azure SQL for production.
- `Jwt`: issuer/audience/signing key. The committed key is a **dev-only**
  placeholder; override via environment variables or Azure Key Vault in production.
- `FileStorage:LocalPath`: where uploads are stored in development.
- `Ai`: `Provider` (`ollama` or `openai`), `Endpoint`, `Model`, `ApiKey` and
  `MaxTokens`. The same build runs on local Ollama or a hosted OpenAI-compatible
  model with no code changes.
- `RateLimit`: `AiPerMinute` (per-user throttle on AI endpoints) and
  `AuthPerMinute` (per-IP throttle on login/register). Rejections return `429`
  with a `Retry-After` header; the AI chat endpoint also caps conversation
  length/size before the model is invoked.

The frontend reads an optional `VITE_API_URL` (defaults to same-origin, which the
dev proxy handles).
