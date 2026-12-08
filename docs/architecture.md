# Architecture

## Overview

The solution is a monolith built on Vertical Slice Architecture. It implements the CQRS pattern with the MediatR library and uses a single PostgreSQL database through Entity Framework Core. The business logic is in a rich domain model based on Domain-Driven Design.

```mermaid
flowchart LR
    Client --> Api[REST API]
    Api --> Mediator[MediatR]
    Mediator --> Commands[Command handlers]
    Mediator --> Queries[Query handlers]
    Commands --> Aggregate[Submission aggregate]
    Commands --> Write[Write repository]
    Queries --> Read[Read repository]
    Write --> Db[(PostgreSQL)]
    Read --> Db
```

| Pattern | Implementation |
|---|---|
| Vertical Slice Architecture | One handler per use case, grouped by feature |
| CQRS | Commands and queries in `Contracts`, separate write and read repositories |
| Mediator | MediatR, in-process dispatch from the controllers to the handlers |
| Aggregate root | `Submission` |
| State machine | `SubmissionStateMachine` |
| Repository and Unit of Work | Repositories over `SubmissionDbContext` |
| Optimistic concurrency | Concurrency token on the aggregate |
| Resource-based authorization | `IAuthorizationService` with `SubmissionAuthorizationHandler` |
| Options | `DatabaseOptions`, validated at startup |

## Projects

| Project | Content |
|---|---|
| `CountrySubmission.Api` | REST API and composition root |
| `CountrySubmission.Submissions` | Application module: domain model, handlers and persistence. Internal, except for the service registration |
| `CountrySubmission.Submissions.Contracts` | Public contracts of the module: commands, queries and DTOs |
| `CountrySubmission.Common.Infrastructure` | Cross-cutting concerns: exception handling, filters, authentication, OpenAPI |
| `CountrySubmission.Common.Configuration` | Strongly typed configuration |

Structure of `CountrySubmission.Submissions`:

- `Domain`: aggregate, entities, value objects and domain exceptions
- `Handlers`: command and query handlers, grouped by feature
- `Services`: workflow state machine and authorization
- `Infrastructure`: EF Core `DbContext`, entity configurations, migrations and repositories

## CQRS

Commands load the `Submission` aggregate through `ISubmissionRepository`, execute a domain method and commit through `IUnitOfWork`.

Queries use `ISubmissionReadRepository`, which projects directly to DTOs with no-tracking queries. Both sides share the same database.

## Domain model

`Submission` is the aggregate root and the consistency boundary. It encapsulates the business invariants and exposes the workflow operations as methods: `UploadDocument`, `AssignReviewer`, `SubmitForReview`, `Approve`, `ReturnForRevision`, `WithdrawFromReview` and `CompleteDistribution`.

| Entity | Description |
|---|---|
| `DraftDocument` | Mutable working document |
| `DocumentSnapshot` | Immutable, versioned copy of the document with a SHA-256 hash |
| `DecisionAttempt` | Review cycle with the snapshot, the assigned Reviewer and the outcome |
| `Distribution` | Completed distribution of the approved snapshot to a recipient |
| `AuditEntry` | Append-only record of a workflow action |

## Workflow

```mermaid
stateDiagram-v2
    [*] --> Draft
    Draft --> PendingReview: submit
    PendingReview --> ReturnedForRevision: return
    ReturnedForRevision --> PendingReview: resubmit
    PendingReview --> Draft: withdraw
    PendingReview --> Approved: approve
    Approved --> Completed: distribute
    Completed --> [*]
```

The workflow is an explicit finite state machine. `SubmissionStateMachine` holds the transition table and the aggregate validates every operation against it. Invalid transitions return `409 Conflict` with the code `invalid_workflow_transition`.

## Command flow

Submitting a document for review:

```mermaid
sequenceDiagram
    actor Editor
    participant Controller
    participant MediatR
    participant Handler as SubmitForReviewCommandHandler
    participant Submission as Submission aggregate
    participant DB as PostgreSQL
    Editor->>Controller: POST /submissions/{id}/submit
    Controller->>MediatR: SubmitForReviewCommand
    MediatR->>Handler: Handle
    Handler->>DB: load aggregate
    Handler->>Handler: authorize and validate Reviewer
    Handler->>Submission: SubmitForReview
    Submission->>Submission: create snapshot, attempt and audit entry
    Handler->>DB: commit transaction
    Controller-->>Editor: 200 OK
```

## Document versioning

Each submission for review creates an immutable `DocumentSnapshot` and a new `DecisionAttempt`. On approval the aggregate stores the reference to the approved snapshot, which is also used by the distribution.

Snapshots, distributions and audit entries are append-only. Decision attempts are closed once, as Approved, Returned or Withdrawn. Immutability is enforced at application level in `SubmissionDbContext` and at database level with triggers. The integrity of a snapshot is verified with its SHA-256 hash on download.

## Authentication and authorization

Development uses a custom authentication handler based on the `X-User-Id` header. All controllers require an authenticated user, and a fallback policy covers the remaining endpoints.

Authorization is resource-based and scoped by country. Editors have access to all submissions of their country. Reviewers have access to the submissions assigned to them.

Separation of duties is an invariant of the aggregate. Every Editor who works on a submission is added to `ContributorIds`, and a contributor cannot be assigned as its Reviewer. A check constraint enforces the same rule in the database.

| Operation | Country Editor | Assigned Reviewer |
|---|---|---|
| Read submission, snapshots, attempts and audit trail | yes | yes |
| Manage the draft, assign a Reviewer, submit, withdraw, distribute | yes | no |
| Approve, return | no | yes |

List queries apply the same rules at database level.

## Transactions and concurrency

Each command is a single unit of work. The state change, the related entities and the audit entry are committed atomically with one `SaveChangesAsync` call.

Concurrent updates are handled with optimistic concurrency control. The aggregate has a concurrency token, and unique constraints act as a second level of protection. Conflicts return `409 Conflict` with the code `concurrency_conflict`.

Approve and return commands carry the `DecisionAttemptId`, which prevents decisions on an outdated document version.

## Database

```mermaid
erDiagram
    Countries ||--o{ UserCountryRoles : has
    Users ||--o{ UserCountryRoles : has
    Countries ||--o{ Recipients : has
    Countries ||--o{ Submissions : has
    Submissions ||--o| DraftDocuments : has
    Submissions ||--o{ DocumentSnapshots : has
    Submissions ||--o{ DecisionAttempts : has
    Submissions ||--o| Distributions : has
    Submissions ||--|{ AuditEntries : has
    DocumentSnapshots ||--|| DecisionAttempts : "reviewed in"
    Recipients ||--o{ Distributions : receives
```

- All objects are in the `submissions` schema, including the migration history.
- Composite foreign keys guarantee that snapshots and attempts belong to the same submission.
- A partial unique index allows a single pending attempt per submission.
- Check constraints protect the consistency of statuses, outcomes and document size.
- Foreign keys use `ON DELETE RESTRICT`.
- The schema is managed with EF Core migrations.

Documents are stored as `bytea`. Metadata queries exclude the binary content.

## Error handling

Exceptions are handled centrally in `ApiExceptionHandler`, an `IExceptionHandler` implementation, and returned as RFC 9457 Problem Details with a machine-readable `code`.

| Status | Meaning |
|---|---|
| 400 | Validation error |
| 401 | Not authenticated |
| 403 | Insufficient permissions |
| 404 | Not found, or not visible to the user |
| 409 | Business rule violation or concurrency conflict |
| 413 | Document larger than 10 MB |
| 415 | Unsupported document format |

## Testing

- Unit tests cover the domain model and the state machine.
- Integration tests run the API with `WebApplicationFactory` against PostgreSQL in Testcontainers.
- Architecture tests verify the project dependencies and the visibility of types.

## Production considerations

- OAuth 2.0 / OpenID Connect with JWT bearer tokens, for example Microsoft Entra ID
- Object storage for documents, for example Azure Blob Storage
- Malware scanning of uploaded files
- Migrations in the CI/CD pipeline and a least-privilege database user
- Observability with OpenTelemetry, and rate limiting
