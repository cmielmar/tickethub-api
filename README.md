# TicketHub API

Event ticket sales API. Create events with a fixed capacity, place orders across one or more
events, cancel an order to return the tickets and refund by the event's policy.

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

The entities enforce their own rules rather than relying on the services to remember. Every property
has a private setter and every change goes through a method:

- `Event.SellTickets()` refuses to sell more than remain; `Event.ReleaseTickets()` won't take
  `TicketsSold` below zero. Those two are the only way the counter moves.
- `Order.AddLine()` recalculates `TotalAmount` on every call, so the total can't drift from the lines
  it's meant to sum.
- `Order.Cancel()` owns `Status`, `CancelledAt` and `RefundAmount` — fields that must move together
  — and refuses a second cancellation, or a refund larger than the order total.
- All three have validating constructors, so an invalid entity can't be built in the first place.

Placing an order mutates the events and inserts the order, then commits once — a single transaction,
so a partial failure can't oversell.

Cancelling reverses that and works out what the customer gets back, which depends on the event:
`Full` always refunds the line, `Tiered` pays everything up to a week out, half up to 48 hours,
then nothing, and `NonRefundable` never pays. Each rule is an `IRefundPolicy`, and
`RefundCalculator` takes every registered policy as an `IEnumerable<IRefundPolicy>` and indexes
them by the kind they handle — so a new rule is a class and one registration, not a `switch` to
hunt down. Because the policy hangs off the event, an order spanning several events refunds
partially. Tickets go back to the pool whatever the money does.

Deliberately stopped there: no aggregate roots, no domain events, no value objects. Three invariants
don't warrant them.

Capacity is read and then written, so simultaneous orders for the last few tickets race. That's
handled optimistically: `Event` carries PostgreSQL's `xmin` system column as a concurrency token,
so an `UPDATE` built from a stale read matches no rows and fails instead of overwriting. The
service then re-reads and tries again, up to three times, and a buyer who never wins gets the same
409 as one who arrived after the last ticket went — from their side those are the same event.

Optimistic rather than a `SELECT ... FOR UPDATE` row lock because contention here is near zero
except in the last moments before a sellout; taking a lock on every order to protect a rare case
is the wrong trade. There's a test that fires 25 simultaneous orders at a two-ticket event, and it
was watched failing — 25 accepted, counter left at 1 — before any of this was written.

## Projects

```
TicketHub.Domain          entities, repository interfaces, exceptions, EventService/OrderService
TicketHub.Infrastructure  EF Core, DbContext, configurations, repository implementations
TicketHub.Api             controllers, API-key auth, ProblemDetails exception mapping
TicketHub.Tests           integration tests over the real pipeline, against real PostgreSQL
```

Domain doesn't reference EF Core or ASP.NET Core — its csproj has no package or project references
at all — and it owns the repository interfaces, which Infrastructure implements.

One honest caveat about that: persistence still works through EF Core's change tracker, so mutating a
loaded entity is saved by the shared `SaveChangesAsync` without any repository call. The interfaces
don't express that, so this isn't the ORM-independence it might look like.

Errors are mapped in one place: `NotFoundException` → 404, `ConflictException` → 409,
`DomainValidationException` → 400, anything else → 500.

## Running it

```bash
docker compose up --build
```

API on `http://localhost:8080`, Swagger at `/swagger`. Dev key is in `appsettings.json`
(`local-dev-key-change-me`). In Development, the API applies EF Core migrations on startup,
so a fresh compose database is ready on first boot.

Or run the API from the CLI against Postgres in a container:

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

Needs Docker running. These go through `WebApplicationFactory`, so real HTTP requests hit the
real pipeline — auth, routing, model binding, error handling — and Testcontainers starts a
throwaway PostgreSQL container per test class, so they run against the same database engine as
production. Covered: the happy paths, 404s, overselling under 25 simultaneous orders, cancelling
twice, bad input, the refund policies including an order spanning events with three different
ones, and missing or wrong API keys.

I started with in-memory SQLite to avoid the Docker dependency and swapped it out after hitting
the reason not to: EF Core's SQLite provider refuses to `ORDER BY` a `DateTimeOffset`, so every
paged query threw at runtime while the rest of the suite stayed green. A test database with
different semantics from the real one tells you things that aren't true.

## Left out on purpose

- No payments. An order is placed without one; a real system would want a gateway and probably
  a `Pending` status first.
- No user accounts — one shared API key instead of JWT or OAuth. Worth being explicit about what
  that costs: every caller is the same principal, so there's nothing to scope data against.
  Anyone holding the key can read or cancel anyone's orders, and order on their behalf. That's a
  consequence of the choice rather than an oversight — fixing it means real identity on the
  token and authorising per customer, not just swapping the key for a JWT.
- Offset pagination (`Skip`/`Take`). Fine here; you'd want keyset pagination if the tables got
  large and people paged deep into them. Page inputs are still bounded at the API edge so invalid
  values return a 400 instead of leaking into EF.
- No confirmation emails.
