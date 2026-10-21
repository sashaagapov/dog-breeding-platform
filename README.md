# Dog Breeding Platform API

An ASP.NET Core 8 and SQLite API for publishing breeder-owned litters. A publication consumes one free listing, records an audit event, and sends a console notification after the database transaction commits.

## See the result

The [service tests](Assignment.Tests/Services/LitterServiceTests.cs) exercise the seeded scenarios below. These are test-asserted outcomes, not a captured production response:

Local check on 2026-10-21: `dotnet test Assignment.slnx` — 12 passed, 0 failed, 0 skipped.

| Request scenario | Verified outcome |
|---|---|
| Breeder 1 publishes approved litter 3 | Status becomes `Published`; `UsedCount` becomes `1`; audit action is `Published for free`; notification is sent once. |
| Breeder 2 tries to publish litter 5 with its free limit exhausted | Litter stays `Approved`; `UsedCount` stays `1`; failed attempt is audited. |
| Breeder 1 lists approved litters | Only litter 3 is returned. |

## Explore the implementation

| Feature | Code | Evidence |
|---|---|---|
| Publication, quotas, audit, notification | [LitterService](Assignment.Api/Services/LitterService.cs) | [Publication tests](Assignment.Tests/Services/LitterServiceTests.cs) |
| Ownership, status filter, pagination | [LittersController](Assignment.Api/Controllers/LittersController.cs) · [LitterService](Assignment.Api/Services/LitterService.cs) | [List tests](Assignment.Tests/Services/LitterServiceTests.cs) |
| Seeded breeders and litters | [DatabaseSeeder](Assignment.Api/Data/DatabaseSeeder.cs) | [Seeder tests](Assignment.Tests/Data/DatabaseSeederTests.cs) |
| HTTP errors and response shape | [Exception middleware](Assignment.Api/Middleware/ExceptionHandlingMiddleware.cs) · [LitterResponse](Assignment.Api/DTOs/LitterResponse.cs) | [API source](Assignment.Api/Program.cs) |

Jump to [seed data](#seed-data), [example requests](#example-requests), [setup](#running-the-project), or [tests](#running-tests).

## Run locally

With the .NET 8 SDK installed, run from the repository root:

```bash
dotnet restore Assignment.slnx
dotnet run --project Assignment.Api
```

Open `http://localhost:5191/swagger` using the default HTTP launch profile. Run `dotnet test Assignment.slnx` to check the business rules. The SQLite database is created and seeded on first startup.

## Business Requirements

- Breeders own litters.
- Only litters with `Approved` status can be published.
- Breeders have a limited number of free publications.
- Successful publication attempts are audited.
- Failed publication attempts caused by exhausted free limits are audited.
- A breeder can list only their own litters.

## Architecture

- `Controllers` handle HTTP routing, headers, query parameters, and DTO mapping.
- `Services` contain business rules and coordinate database updates.
- `Entities` represent the persisted domain model.
- `DTOs` define API response shapes and avoid exposing EF entities directly.
- `AppDbContext` configures EF Core tables, keys, and enum storage.
- `Middleware` translates exceptions into standardized JSON error responses.
- `Exceptions` represent expected application errors such as validation, forbidden access, missing records, and domain rule violations.
- `Notification service` simulates sending a notification after successful publication.
- `Tests` verify the core business rules and seed behavior.

The solution does not use CQRS, MediatR, Repository Pattern, AutoMapper, or multiple architecture projects because the assignment is small. Adding those patterns would increase complexity without improving clarity for this scope.

## Publish Workflow

```http
POST /api/litters/{litterId}/publish
X-Breeder-Id: 1
```

The publish endpoint:

- validates the `X-Breeder-Id` header;
- verifies that the litter exists;
- verifies that the breeder owns the litter;
- allows publication only when the litter status is `Approved`;
- checks the breeder's free publication limit;
- starts a database transaction when the publication can proceed;
- increments `UsedCount`;
- changes the litter status to `Published`;
- creates an `AuditLog` with action `"Published for free"`;
- commits the transaction;
- calls `INotificationService` only after the commit succeeds.

If the free limit is exhausted, the API:

- does not change the litter status;
- does not increment `UsedCount`;
- creates an `AuditLog` with action `"Publish attempt failed - limits exceeded"`;
- returns a domain error.

## List Endpoint

```http
GET /api/litters
X-Breeder-Id: 1
```

The list endpoint:

- validates the `X-Breeder-Id` header;
- returns only litters owned by that breeder;
- supports optional status filtering;
- supports `pageNumber`;
- supports `pageSize`.

Example query:

```http
GET /api/litters?status=Approved&pageNumber=1&pageSize=10
X-Breeder-Id: 1
```

## Error Handling

The API uses custom exceptions:

- `ValidationException`
- `NotFoundException`
- `ForbiddenException`
- `DomainException`

`ExceptionHandlingMiddleware` catches these exceptions and returns standardized JSON:

```json
{
  "statusCode": 400,
  "error": "Only approved litters can be published."
}
```

Unexpected exceptions return a generic message and do not expose stack traces.

## Seed Data

The SQLite database is created automatically on startup if it does not exist. Seed data is idempotent and is inserted only when the database is empty.

Seeded breeder benefits:

| BreederId | FreeLimit | UsedCount |
|---:|---:|---:|
| 1 | 3 | 0 |
| 2 | 1 | 1 |

Seeded litters:

| LitterId | BreederId | Status |
|---:|---:|---|
| 1 | 1 | Draft |
| 2 | 1 | Submitted |
| 3 | 1 | Approved |
| 4 | 1 | Published |
| 5 | 2 | Approved |

Manual testing examples:

- publish litter `3` as breeder `1` for a successful publication;
- publish litter `1` as breeder `1` to test invalid status;
- publish litter `5` as breeder `1` to test wrong owner;
- publish litter `5` as breeder `2` to test exhausted free limit.

## Running the Project

```bash
dotnet restore Assignment.slnx
dotnet run --project Assignment.Api
```

When running in development mode, Swagger UI is available at the URL printed by ASP.NET Core with `/swagger` appended.

## Running Tests

```bash
dotnet test Assignment.slnx
```

The tests cover publication rules, notification behavior, filtering, pagination, and seed idempotency.

## Example Requests

List litters:

```bash
curl -H "X-Breeder-Id: 1" "http://localhost:5191/api/litters"
```

Filter by status:

```bash
curl -H "X-Breeder-Id: 1" "http://localhost:5191/api/litters?status=Approved"
```

Use pagination:

```bash
curl -H "X-Breeder-Id: 1" "http://localhost:5191/api/litters?pageNumber=1&pageSize=2"
```

Publish an approved litter:

```bash
curl -X POST -H "X-Breeder-Id: 1" "http://localhost:5191/api/litters/3/publish"
```

The HTTP launch profile uses port `5191`. If the app starts on a different port, use the address printed in the console. A successful publish returns HTTP `204 No Content`; the list endpoint returns JSON with `id`, `breederId`, `status`, and `createdAt`.

## Design Decisions

- SQLite is used because it is lightweight, relational, and easy to run locally.
- Business rules live in `LitterService` so controllers stay focused on HTTP concerns.
- A transaction is used for successful publication so `UsedCount`, status change, and audit creation succeed or fail together.
- Notification is sent only after the transaction commits to avoid notifying users about a failed database update.
- Seed data is idempotent so restarting the app does not duplicate or reset records.
- `LitterStatus` is stored as a string for readable database values.
- DTOs keep API responses separate from EF Core entities.
- The API has one domain service, one controller, and a SQLite database.

## Possible Improvements

- Add integration tests for the HTTP layer.
- Replace the simulated breeder header with real authentication.
- Add optimistic concurrency for simultaneous publish attempts.
- Add EF Core migrations for production database evolution.
- Add structured logging.
