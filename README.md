# Offer System – Async Approval Workflow Demo

## Description
A demo-ready offer management system showcasing:
- Modular monolith architecture
- Async approval workflow
- Outbox pattern
- RabbitMQ + Hangfire
- Fully dockerized API, UI, Postgres, RabbitMQ

## Architecture Overview
- Modular monolith (API + BuildingBlocks + Modules) for offers/approvals.
- React UI for interacting with the API.
- Async processing via Outbox + RabbitMQ.
- Background jobs with Hangfire.

```
Client (React UI)
    |
    v
API (Minimal APIs) --writes--> Postgres (offers, approvals, outbox)
    |
    v
Outbox Dispatcher (Hangfire) --publishes--> RabbitMQ
    |
    v
Consumers update approvals/offers asynchronously
```

## Solution Structure
- `OfferSystem.Api`
- `OfferSystem.BuildingBlocks`
- `OfferSystem.Modules.Offers`
- `OfferSystem.Modules.Approvals`
- `OfferSystem.Modules.Pricing`
- `web/app` (React UI)

## Tech Stack
**Backend**
- .NET 9
- ASP.NET Core Minimal APIs
- EF Core
- PostgreSQL
- RabbitMQ
- Hangfire

**Frontend**
- React
- Fetch API
- Header-based mock auth

**Infrastructure**
- Docker
- Docker Compose

## Key Patterns Demonstrated
- Modular Monolith
- Outbox Pattern
- Async Messaging
- Background Processing
- Role-based Approval Flow

## Running the Project
Prerequisite: Docker Desktop

Command:
```bash
docker compose up --build
```

Access URLs:
- Swagger: http://localhost:5175/swagger
- UI: http://localhost:5173
- Hangfire: http://localhost:5175/hangfire
- RabbitMQ UI: http://localhost:15672 (user: app / pass: app)

## Demo Flow
1) Create offer  
2) Add items  
3) Submit offer  
4) Switch role  
5) Approve / Reject  

Headers: `X-User` and `X-Role` are mock auth headers sent by the UI (or add them manually in Swagger).

## Purpose
Portfolio/demo project focused on:
- Architecture
- Async workflows
- Real-world backend patterns

Not production-hardened by design.

## Notes
- Auth is mocked.
- Approval rules are extensible.
- Focus is clarity and demonstration.
