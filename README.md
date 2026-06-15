# PipelineAPI — Contact & Sales Pipeline Manager

[![CI](https://github.com/joseknowstheway/pipeline-api/actions/workflows/ci.yml/badge.svg)](https://github.com/joseknowstheway/pipeline-api/actions/workflows/ci.yml)

A production-quality REST API built with **ASP.NET Core 8**, **Entity Framework Core 8**, and **JWT authentication**. It models a real sales pipeline: contacts move through defined stages, activities are logged as notes, and every endpoint is secured, validated, and unit-tested.

The architecture deliberately mirrors professional enterprise patterns — layered services, repository abstraction, global error handling, and a full unit-test suite — so the codebase can be walked through in a technical interview without caveats.

---

## Quickstart

**With Docker — zero setup:**

```bash
git clone https://github.com/joseknowstheway/pipeline-api
cd pipeline-api
docker-compose up
```

- API: `http://localhost:5000`
- Swagger UI: `http://localhost:5000/swagger`

**Without Docker** (requires the .NET 8 SDK):

```bash
dotnet run --project PipelineAPI
```

The SQLite database and schema are created automatically on first run (migrations are applied at startup). Run the tests with:

```bash
dotnet test
```

No database or HTTP server is required for tests — they mock all dependencies and run in about a second.

---

## Tech Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core 8 Web API |
| ORM | Entity Framework Core 8 |
| Database | SQLite (dev) / SQL Server (prod-ready) |
| Authentication | JWT Bearer tokens |
| Password hashing | BCrypt.Net-Next |
| Testing | xUnit + Moq + FluentAssertions |
| API Docs | Swagger / OpenAPI |
| Containerization | Docker + docker-compose |
| CI | GitHub Actions |

---

## API Endpoints

### Auth

| Method | Endpoint | Auth | Description |
|---|---|---|---|
| POST | `/api/auth/register` | No | Create a new user account |
| POST | `/api/auth/login` | No | Authenticate and receive a JWT |

### Contacts

| Method | Endpoint | Auth | Description |
|---|---|---|---|
| GET | `/api/contacts` | Yes | List contacts (paginated, filterable, searchable) |
| GET | `/api/contacts/{id}` | Yes | Get one contact with their notes |
| POST | `/api/contacts` | Yes | Create a contact |
| PUT | `/api/contacts/{id}` | Yes | Replace a contact's details |
| PATCH | `/api/contacts/{id}/stage` | Yes | Move a contact to a new pipeline stage |
| DELETE | `/api/contacts/{id}` | Yes | Delete a contact and its notes |

### Notes

| Method | Endpoint | Auth | Description |
|---|---|---|---|
| GET | `/api/contacts/{id}/notes` | Yes | List notes for a contact |
| POST | `/api/contacts/{id}/notes` | Yes | Add a note to a contact |
| DELETE | `/api/contacts/{id}/notes/{noteId}` | Yes | Delete a specific note |

All endpoints except `register` and `login` require an `Authorization: Bearer <token>` header.

### Query parameters for `GET /api/contacts`

| Parameter | Default | Description |
|---|---|---|
| `page` | 1 | Page number |
| `pageSize` | 10 | Results per page (max 50) |
| `search` | — | Matches first name, last name, email, company |
| `stage` | — | Filter by stage (`Lead`, `Qualified`, `Proposal`, `Won`, `Lost`) |
| `sortBy` | `createdAt` | `email`, `company`, `lastName`, `updatedAt`, `createdAt` |
| `sortDir` | `asc` | `asc` or `desc` |

Filtering, searching, sorting, and paging all happen server-side in a single EF Core query.

---

## Architecture

```
Controllers  →  Services  →  Repositories  →  EF Core / SQLite
  (HTTP only)   (business     (all data
                 logic,        access)
                 unit-tested)
```

- **Controllers** handle HTTP only — bind input, call a service, return a status code. No business logic, no EF queries.
- **Services** hold all business logic and are the only layer unit-tested. They receive mocked repositories in tests — no database required.
- **Repositories** own every EF Core query. Swapping the database engine touches only this layer.
- **DTOs** keep entity models off the wire, preventing schema leakage and over-posting.

See [`concept_walkthrough.md`](concept_walkthrough.md) for a chunk-by-chunk explanation of the design decisions — written as interview-prep notes.

---

## Design Decisions

- **Enum stored as a string** — the `Stage` column holds `"Lead"`, `"Won"`, etc. so the database is readable without a lookup table, while the enum still enforces valid values at compile time.
- **404, not 403, for another user's resource** — returning 403 would confirm the resource exists. 404 treats it as simply absent from the caller's view: more secure, and accurate from their perspective.
- **DTOs instead of entities on the wire** — an explicit, stable API contract that can't accidentally expose an internal field (like `PasswordHash`) and blocks over-posting.
- **Mocked repositories in tests, not the EF in-memory provider** — the in-memory provider behaves differently from real SQL; mocking the interface tests the service logic in true isolation.
- **Owner id comes from the JWT, never the request** — every query is scoped to the authenticated user, so ids can't be used to reach another user's data.

---

## What Would Come Next

Intentionally out of scope to keep the project focused:

- Email trigger (SendGrid) when a contact reaches the Proposal stage
- Real-time pipeline updates via SignalR
- A React frontend over the existing API
- Role-based access (Admin vs Member)
- Append-only audit log of every stage change

---

## Screenshots

> Add two screenshots before sharing the repo:
> 1. **Swagger UI** at `http://localhost:5000/swagger` showing the endpoints and the green **Authorize** button.
> 2. **`dotnet test`** output showing all tests passing.
