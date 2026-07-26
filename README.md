# TicketHub API

A small ASP.NET Core Web API for event ticket sales: create events with a fixed ticket
capacity, place multi-line orders against one or more events, and cancel orders (returning
tickets to inventory). This is a portfolio/practice project, not a production system — see
**Tradeoffs & what's simplified** below for what's deliberately left out.

## Domain

- **Event** — a ticketed event (name, venue, category, start time, ticket price, capacity).
  `TicketsRemaining` is computed from `TicketCapacity - TicketsSold`.
- **Order** — a customer's order, containing one or more lines. Status: `Placed` → `Cancelled`.
- **OrderLine** — a quantity of tickets for one event within an order, with the unit price
  captured at the time of purchase (so later event repricing doesn't retroactively change
  historical orders).

Placing an order checks and reserves capacity for each event line, then commits the new order
and the updated ticket counts in a single `SaveChangesAsync` (EF Core wraps that in one
transaction, so it's all-or-nothing). Cancelling an order returns that capacity.

**Known limitation:** capacity checking is read-then-write with no concurrency control, so two
simultaneous orders for the last few tickets can both pass the check and oversell the event.
Closing that would mean either optimistic concurrency (a `RowVersion` token on `Event`, retrying
on conflict) or a pessimistic row lock (`SELECT ... FOR UPDATE`). Both were left out on purpose:
they add real complexity, and the row-lock version can't be meaningfully covered by the SQLite
based test suite, so it would be shipped effectively untested. Documented rather than half-solved.

## Architecture

```
TicketHub.Domain           Entities, enums, repository interfaces, domain exceptions, and
                            EventService/OrderService (business rules). No dependency on
                            EF Core, ASP.NET Core, or any framework.

TicketHub.Infrastructure    EF Core DbContext, entity configurations (indexes, relationships),
                            repository implementations, Npgsql provider, DI registration.
                            Depends on Domain only.

TicketHub.Api               Controllers, Program.cs, API-key auth handler, centralized
                            ProblemDetails exception mapping. Depends on Domain + Infrastructure.

TicketHub.Tests             Integration tests via WebApplicationFactory, running the real
                            pipeline (auth, exception handling, controllers) against an
                            in-memory SQLite database instead of Postgres.
```

Dependencies point from Api → Infrastructure → Domain, and Domain has no outward dependencies
(Dependency Inversion Principle) — `EventService`/`OrderService` are testable without EF Core
or a database at all, since they only depend on repository *interfaces*.

## Running it

### With Docker (Postgres + API)

```bash
docker compose up --build
```

The API listens on `http://localhost:8080`. Swagger UI is available at `/swagger` when
`ASPNETCORE_ENVIRONMENT=Development`. All endpoints require an `X-Api-Key` header — default
dev key (see `appsettings.json`): `local-dev-key-change-me`.

### Locally (without Docker)

```bash
# 1. Start Postgres only
docker compose up postgres -d

# 2. Restore, then generate the initial migration (not included in this repo —
#    see "A note on this build environment" below)
cd TicketHub.Infrastructure
dotnet ef migrations add InitialCreate --startup-project ../TicketHub.Api
dotnet ef database update --startup-project ../TicketHub.Api

# 3. Run the API
cd ../TicketHub.Api
dotnet run
```

### Tests

```bash
dotnet test
```

Tests spin up the full ASP.NET Core pipeline via `WebApplicationFactory<Program>` against a
private in-memory SQLite database — no Docker or Postgres required.

## A note on this build environment

This project was scaffolded in a sandboxed environment with no NuGet registry access, which
limits what could be verified there:

- `TicketHub.Domain` and `TicketHub.Api` (controllers, DTOs, auth handler, exception handler)
  **were compiled clean** — they only need framework references, so they could be type-checked
  offline.
- `TicketHub.Infrastructure` and `TicketHub.Tests` **could not be compiled** — they need EF Core
  and xunit from NuGet. Their contracts were cross-checked by hand against the interfaces they
  implement, but they have not seen a compiler.

So: run `dotnet restore`, `dotnet build`, and `dotnet test` as the first step. If a package
version fails to resolve, bump the patch version — the major (10.x) should be correct. The EF
Core migration is not included; generate it with `dotnet ef migrations add InitialCreate`.

## What this demonstrates

- **SOLID in practice**: Domain has zero framework dependencies (Dependency Inversion);
  `EventService` and `OrderService` are split by responsibility rather than one large service
  class; repository interfaces mean the Npgsql implementation can be swapped (e.g. for the
  SQLite one used in tests) without touching business logic.
- **Knowing what to leave out**: the oversell race condition above is identified, explained,
  and deliberately not solved, with the reasoning written down. Recognising a problem and
  scoping it out on purpose is a different (and more useful) signal than reaching for the
  most sophisticated available fix.
- **EF Core relationships & indexing**: one-to-many `Order → OrderLine`, indexes matched to
  actual query shapes (e.g. `(CustomerEmail, CreatedAt)` supports the customer-orders endpoint's
  filter and sort without an in-memory pass).
- **Consistent error handling**: a single `IExceptionHandler` maps domain exceptions
  (`NotFoundException`, `ConflictException`, `DomainValidationException`) to RFC 7807
  `ProblemDetails` responses with correct status codes.
- **Integration testing**: `WebApplicationFactory` tests exercise real HTTP requests through
  the real pipeline — auth, routing, model binding, exception handling. Covers happy path,
  404, conflict (overselling, double-cancel), validation, and auth edge cases.
- **A real Adapter**: `EventRepository`/`OrderRepository` adapt EF Core's `DbContext` to the
  Domain-owned repository interfaces — Domain and Api never reference EF Core directly.

## Tradeoffs & what's simplified

- No payment processing — an order is "placed" without any payment step. A real system would
  need a payment gateway integration and likely a `Pending` status before `Placed`.
- No real user/identity management — a single shared API key rather than per-user JWT/OAuth.
- No concurrency control on ticket capacity (see **Known limitation** above) — concurrent
  orders can oversell. A production system would need optimistic concurrency, a row lock, or
  a pre-reserved inventory counter, chosen based on expected contention.
- Pagination is offset-based (`Skip`/`Take`); fine at this scale, would move to keyset
  pagination if a table were expected to reach very large row counts with deep paging.
- No email/notification on order confirmation or cancellation — out of scope for a demo.
