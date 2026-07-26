# TicketHub API

![CI](https://github.com/USERNAME/tickethub-api/actions/workflows/ci.yml/badge.svg)

A compact ASP.NET Core Web API for event ticket sales: create events with a fixed ticket
capacity, place multi-line orders against one or more events, and cancel orders (returning
tickets to inventory).

Deliberately layered and boring — no CQRS, no mediator, no mapping library. The point is
readable code with the dependency direction and testing story done properly; see
**Tradeoffs & what's simplified** for what was left out on purpose.

## API

| Method | Route | Purpose |
| --- | --- | --- |
| `POST` | `/api/events` | Create an event |
| `GET` | `/api/events` | List events (paged, filter by category) |
| `GET` | `/api/events/{eventId}` | Get one event |
| `POST` | `/api/orders` | Place an order across one or more events |
| `GET` | `/api/orders/{orderId}` | Get one order |
| `GET` | `/api/customers/{customerEmail}/orders` | List a customer's orders (paged) |
| `POST` | `/api/orders/{orderId}/cancel` | Cancel an order, returning tickets to inventory |

All routes require an `X-Api-Key` header.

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

# 2. Apply the schema
cd TicketHub.Infrastructure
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
