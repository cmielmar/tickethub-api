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

Placing an order validates and reserves capacity per event line inside a single transaction;
cancelling an order returns that capacity. Concurrent purchases against the same event are
serialized with a `SELECT ... FOR UPDATE` row lock (Postgres) so two requests can't both read
"2 remaining" and jointly oversell the event.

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
private in-memory SQLite database — no Docker or Postgres required. Note: the Postgres-only
`FOR UPDATE` row-locking path in `EventRepository.GetForUpdateAsync` falls back to a plain
read on SQLite (see the comment in that file) since SQLite has no equivalent syntax.

## A note on this build environment

This project was scaffolded and written in a sandboxed environment with no NuGet registry
access, so **the code has not been compiled or test-run in that environment** — there was no
way to restore EF Core, xunit, or any other package. Everything here was written carefully by
hand against known ASP.NET Core 10 / EF Core 10 APIs, but you should run `dotnet restore`,
`dotnet build`, and `dotnet test` yourself as the first step, and treat this as a strong draft
rather than a verified-green build. If a package version fails to resolve on restore, bump the
patch version — the major version (10.x) should be correct. The EF Core migration is likewise
not included — generate it with `dotnet ef migrations add InitialCreate` once you can restore.

## What this demonstrates

- **SOLID in practice**: Domain has zero framework dependencies (Dependency Inversion);
  `EventService` and `OrderService` are split by responsibility rather than one large service
  class; repository interfaces mean the Npgsql implementation can be swapped (e.g. for the
  SQLite one used in tests) without touching business logic.
- **A real concurrency concern, handled deliberately**: overselling an event's capacity under
  concurrent orders is a genuine race condition, not a hypothetical — `GetForUpdateAsync` takes
  a row lock inside a transaction specifically to close it, with a documented, deliberate
  fallback for the SQLite test provider that doesn't support the same locking syntax.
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
- Pessimistic locking (`FOR UPDATE`) is a simple, correct way to prevent overselling at this
  scale; a high-throughput ticketing system would likely need a different strategy (e.g.
  a pre-reserved inventory counter with optimistic concurrency, or a queue) to avoid
  serializing all purchases for a popular event through a single row lock.
- Pagination is offset-based (`Skip`/`Take`); fine at this scale, would move to keyset
  pagination if a table were expected to reach very large row counts with deep paging.
- No email/notification on order confirmation or cancellation — out of scope for a demo.
