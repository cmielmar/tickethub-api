# TicketHub API

Event ticket sales API. Create events with a fixed capacity, place orders across one or more
events, cancel an order to return the tickets.

Plain layered ASP.NET Core — no CQRS, no mediator, no mapping library. I wanted something small
enough to read in one sitting.

## Endpoints

| Method | Route | |
| --- | --- | --- |
| `POST` | `/api/events` | Create an event |
| `GET` | `/api/events` | List events (paged, optional category filter) |
| `GET` | `/api/events/{eventId}` | Get one event |
| `POST` | `/api/orders` | Place an order |
| `GET` | `/api/orders/{orderId}` | Get one order |
| `GET` | `/api/customers/{customerEmail}/orders` | A customer's orders (paged) |
| `POST` | `/api/orders/{orderId}/cancel` | Cancel an order |

Everything needs an `X-Api-Key` header.

## Model

Three entities. `Event` holds capacity and a `TicketsSold` counter, `Order` has a status and
many `OrderLine`s, and each line stores the quantity plus the unit price at the time of
purchase — so repricing an event later doesn't rewrite old orders.

Placing an order checks remaining capacity per line, bumps `TicketsSold`, and saves the order
and the updated counters in one `SaveChangesAsync`, which EF Core runs in a single transaction.
Cancelling reverses it.

There's a race here worth being upfront about: capacity is read and then written with nothing
in between, so two orders arriving at the same time for the last two tickets can both succeed.
Fixing it properly means a `RowVersion` on `Event` with retry, or a `SELECT ... FOR UPDATE`
row lock. I skipped both — the lock version in particular can't be tested against SQLite,
and shipping an untested lock seemed worse than documenting the gap.

## Projects

```
TicketHub.Domain          entities, repository interfaces, exceptions, EventService/OrderService
TicketHub.Infrastructure  EF Core, DbContext, configurations, repository implementations
TicketHub.Api             controllers, API-key auth, ProblemDetails exception mapping
TicketHub.Tests           integration tests over the real pipeline, against in-memory SQLite
```

Domain doesn't reference EF Core or ASP.NET Core, and it owns the repository interfaces —
Infrastructure implements them. So the services can be tested with fakes and no database.
Errors are mapped in one place: `NotFoundException` → 404, `ConflictException` → 409,
`DomainValidationException` → 400, anything else → 500.

## Running it

```bash
docker compose up --build
```

API on `http://localhost:8080`, Swagger at `/swagger`. Dev key is in `appsettings.json`
(`local-dev-key-change-me`).

Without Docker:

```bash
docker compose up postgres -d

cd TicketHub.Infrastructure
dotnet ef database update --startup-project ../TicketHub.Api

cd ../TicketHub.Api
dotnet run
```

## Tests

```bash
dotnet test
```

These go through `WebApplicationFactory`, so real HTTP requests hit the real pipeline —
auth, routing, model binding, error handling. They run against in-memory SQLite, so there's
nothing to install or start first. Covered: the happy paths, 404s, overselling, cancelling
twice, bad input, and missing or wrong API keys.

## Left out on purpose

- No payments. An order is placed without one; a real system would want a gateway and probably
  a `Pending` status first.
- No user accounts — one shared API key instead of JWT or OAuth.
- No concurrency control on capacity, as above.
- Offset pagination (`Skip`/`Take`). Fine here; you'd want keyset pagination if the tables got
  large and people paged deep into them.
- No confirmation emails.
