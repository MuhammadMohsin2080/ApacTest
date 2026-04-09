# ApacTest

School canteen ordering API. Parents place orders for students, money comes out of a wallet, stock gets tracked per day.

## Tech stack

- .NET 8, C#
- SQL Server (EF Core)
- MediatR + FluentValidation
- NUnit, FluentAssertions

## Project structure

```
src/
  ApacTest.Domain            → entities, enums, exceptions
  ApacTest.Application       → commands, queries, validators, DTOs
  ApacTest.Infrastructure    → EF Core, migrations, seeding
  ApacTest.Api               → controllers, middleware, startup

tests/
  ApacTest.Domain.Tests      → domain + handler unit tests
  ApacTest.Application.Tests → validator, query handler, pipeline tests
  ApacTest.Api.Tests         → integration tests (in-memory SQLite)
```

## Getting started

You need .NET 8 SDK and a SQL Server instance (LocalDB works fine).

Update the connection string in `src/ApacTest.Api/appsettings.json` if your SQL Server setup is different:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=(LocalDb)\\Local;Database=ApacTestDb;Trusted_Connection=True;TrustServerCertificate=True;"
}
```

Then run:

```
cd src/ApacTest.Api
dotnet run
```

On first startup the app runs migrations and seeds some test data — a parent with $100 wallet, a student with a nut allergy, a canteen open Monday–Friday with 9:30 AM cutoff, and three menu items.

Swagger is at `/swagger` when running in development mode.

## Running tests

```
dotnet test
```

67 tests total — 34 domain, 24 application, 9 integration.

## API

### POST /orders

Create an order. Supports an optional `Idempotency-Key` header.

```
curl -X POST http://localhost:5000/orders \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: my-key-123" \
  -d '{
    "parentId": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
    "studentId": "b2c3d4e5-f6a7-8901-bcde-f12345678901",
    "canteenId": "c3d4e5f6-a7b8-9012-cdef-123456789012",
    "fulfilmentDate": "2026-04-06",
    "items": [
      { "menuItemId": "d4e5f6a7-b8c9-0123-defa-234567890123", "quantity": 2 },
      { "menuItemId": "e5f6a7b8-c9d0-1234-efab-345678901234", "quantity": 1 }
    ]
  }'
```

Returns `201` with the order, or `400` for validation errors, or `422` for business rule failures (past cutoff, allergen conflict, insufficient balance/stock, etc).

### GET /orders/{id}

Get an order by ID. Returns `200` or `404`.

### GET /orders

List all orders.

## How it works

- Parent places an order for a specific student and canteen
- System checks: canteen is open that day, cutoff hasn't passed, no allergen conflicts, enough stock, enough wallet balance
- If everything passes, it creates the order, debits the wallet, and increments daily stock counts — all in one transaction
- Duplicate requests with the same idempotency key return the original order without charging again

## EF Core migrations

Migrations are applied automatically on startup. To manage them manually:

```
dotnet dotnet-ef migrations add <Name> --project src/ApacTest.Infrastructure --startup-project src/ApacTest.Api --output-dir Persistence/Migrations
dotnet dotnet-ef database update --project src/ApacTest.Infrastructure --startup-project src/ApacTest.Api
```

## Architecture

The app follows clean architecture. Dependencies point inward — nothing in Domain knows about EF Core or HTTP.

```
HTTP Request
    ↓
Controller (thin, just maps request to command/query)
    ↓
MediatR Pipeline
    ↓ runs FluentValidation first
Command / Query Handler
    ↓ calls domain entities for business logic
Domain Layer (Parent, Student, Canteen, Order, MenuItem, DailyStock)
    ↓
EF Core → SQL Server
```

**Domain** has zero dependencies. Business rules like cutoff checks, allergen matching, wallet balance, and stock limits all live on the entities themselves.

**Application** defines commands, queries, DTOs, and interfaces. It doesn't know about SQL Server — just talks to `IAppDbContext`.

**Infrastructure** implements the interfaces. EF Core, migrations, seeding, the clock provider — all here.

**Api** wires everything together. Controllers are thin — they build a command, send it through MediatR, return the result. Exception middleware handles mapping domain/validation errors to HTTP status codes.

### Request flow for creating an order

1. Controller receives POST, builds `CreateOrderCommand`, sends via MediatR
2. `ValidationBehaviour` runs `CreateOrderCommandValidator` — rejects bad input with 400
3. `CreateOrderCommandHandler` kicks in:
   - Checks idempotency key (return existing order if duplicate)
   - Loads parent, student, canteen from DB
   - Validates cutoff time, open day, allergens, stock, wallet balance
   - Creates order, debits wallet, increments daily stock
   - Saves everything in one transaction
4. Returns the order response, controller wraps it in 201 Created

### Concurrency

`Parent.Version` and `DailyStock.Version` use SQL Server's `rowversion`. If two requests try to debit the same wallet or update the same stock row at the same time, EF Core throws `DbUpdateConcurrencyException` and the second request fails instead of silently overselling.

### For production

See [ARCHITECTURE.md](ARCHITECTURE.md) for the full production architecture — API gateway, outbox pattern, message bus, POS integration, and how you'd handle auth, time zones, and refunds at scale.

## How to run step by step

1. **Install .NET 8 SDK** from https://dotnet.microsoft.com/download/dotnet/8.0

2. **Make sure SQL Server is available.** LocalDB comes with Visual Studio and works out of the box. If you're using a different instance, update the connection string in `src/ApacTest.Api/appsettings.json`.

3. **Clone and go to the project folder:**
   ```
   cd ApacTest
   ```

4. **Run the API:**
   ```
   dotnet run --project src/ApacTest.Api
   ```
   First run will create the database, apply migrations, and seed test data automatically.

5. **Open Swagger UI** at http://localhost:5000/swagger to try the endpoints.

6. **Run all tests:**
   ```
   dotnet test
   ```
   You should see 67 passing tests (34 domain + 24 application + 9 integration).

### Seed data you get on first run

| Entity | Details |
|--------|---------|
| Parent | Jane Smith, jane.smith@example.com, $100 wallet |
| Student | Tom Smith, nut allergy |
| Canteen | Sydney Primary School Canteen, Mon–Fri, 9:30 AM cutoff |
| Menu items | Cheese Sandwich $5.50 (dairy), Fruit Salad $3.00, Peanut Butter Cookie $2.50 (nuts, dairy) |

Use the IDs from the sample curl above — they match the seeded data.
