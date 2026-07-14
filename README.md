# Dog Breeding Platform API

## Overview

Dog Breeding Platform API is an ASP.NET Core 8 Web API for managing dog litter publication workflows. It models breeder-owned litters, breeder free-publication benefits, audit logs, status filtering, and pagination.

The project is intentionally small and focused on the assignment requirements rather than framework-heavy architecture.

## Business Requirements

- Breeders own litters.
- Only litters with `Approved` status can be published.
- Breeders have a limited number of free publications.
- Successful publication attempts are audited.
- Failed publication attempts caused by exhausted free limits are audited.
- A breeder can list only their own litters.

## Implementation Approach

1. Model the required domain entities.
2. Configure EF Core and SQLite.
3. Add idempotent seed data.
4. Implement publication business rules in `LitterService`.
5. Keep controllers focused on HTTP concerns.
6. Add global exception middleware.
7. Add filtering and pagination.
8. Cover business rules with tests.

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

The current test suite contains 12 tests covering publication rules, notification behavior, filtering, pagination, and seed idempotency.

## Example Requests

List litters:

```bash
curl -H "X-Breeder-Id: 1" "http://localhost:5000/api/litters"
```

Filter by status:

```bash
curl -H "X-Breeder-Id: 1" "http://localhost:5000/api/litters?status=Approved"
```

Use pagination:

```bash
curl -H "X-Breeder-Id: 1" "http://localhost:5000/api/litters?pageNumber=1&pageSize=2"
```

Publish an approved litter:

```bash
curl -X POST -H "X-Breeder-Id: 1" "http://localhost:5000/api/litters/3/publish"
```

If the app starts on a different port, replace `5000` with the port printed in the console.

## Design Decisions

- SQLite is used because it is lightweight, relational, and easy to run locally.
- Business rules live in `LitterService` so controllers stay focused on HTTP concerns.
- A transaction is used for successful publication so `UsedCount`, status change, and audit creation succeed or fail together.
- Notification is sent only after the transaction commits to avoid notifying users about a failed database update.
- Seed data is idempotent so restarting the app does not duplicate or reset records.
- `LitterStatus` is stored as a string for readable database values.
- DTOs keep API responses separate from EF Core entities.
- The architecture remains intentionally simple for a Junior/Trainee-level assignment.

## Possible Improvements

- Add integration tests for the HTTP layer.
- Replace the simulated breeder header with real authentication.
- Add optimistic concurrency for simultaneous publish attempts.
- Add EF Core migrations for production database evolution.
- Add structured logging.
