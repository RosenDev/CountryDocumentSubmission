# Architecture

This document explains how the service works and why it is built this way. The [README](../README.md) covers how to run it and the assumptions behind it.

## 1. Overview

```mermaid
flowchart LR
    Client -->|"HTTP, X-User-Id (development)"| Api
    subgraph Process["One ASP.NET Core process"]
        Api["Api<br/>controllers"]
        Contracts["Submissions.Contracts<br/>commands, queries, models"]
        Handlers["Submissions (internal)<br/>handlers"]
        Domain["Submissions (internal)<br/>domain, workflow table"]
        Data["Submissions (internal)<br/>repositories, EF Core"]
        Api -->|"IMediator.Send"| Contracts
        Contracts -.->|handled by| Handlers
        Handlers --> Domain
        Handlers --> Data
    end
    Data --> Db[("PostgreSQL<br/>state, documents, audit")]
```

**Why one deployable.** The workflow is small, and its main promise is consistency: state, snapshot and audit entry must change together. One process and one database give that with an ordinary transaction. Microservices or a message broker would replace it with distributed coordination and solve no problem this service has.

### Project dependencies

```mermaid
flowchart TB
    Api --> Contracts["Submissions.Contracts"]
    Api -->|registration only| Submissions
    Api --> CommonInfra["Common.Infrastructure"]
    Api --> CommonConfig["Common.Configuration"]
    Submissions --> Contracts
    Submissions --> CommonInfra
    Submissions --> CommonConfig
```

**Vertical slices.** A feature is a command or query in `Contracts` and one handler in `Integrations`. The handler holds the whole use case: load, authorize, call the domain, save. Logic moves to `Services` only when several handlers need it. Today that is the workflow table and the authorization check.

**Why one internal project instead of one per layer.** Separate Domain, Application and Infrastructure projects suit a large code base. Here they meant many projects with little code in each, and one feature spread over all of them. The boundary that matters is the one towards callers, and `internal` enforces it: `SubmissionsExtensions`, which registers the services, is the only public type. The price is that the compiler no longer stops an entity from using EF Core; reviews have to.

**Shared code.** `Common.Infrastructure` knows nothing about submissions. It maps its own exception types to HTTP, and finds users through `IUserDirectory`, which the application implements.

`ArchitectureTests` fails when the application exposes another type, when the API project contains anything but controllers, or when a shared project references the application.

**Adding a second application** means another pair of projects and one line in `Program.cs`. Countries, users and recipients would be the first candidate, with `ICountryRepository` as the boundary. Splitting them now would replace foreign keys with synchronisation and gain nothing yet.

**Models and mapping.** Requests and responses live in `Contracts/Models`. Extension methods map requests to commands and entities to DTOs by hand. Drafts and snapshots are projected in SQL instead, so that listing them never loads a document.

## 2. Domain model

```mermaid
classDiagram
    class Submission {
        <<aggregate root>>
        CountryId
        EditorId
        AssignedReviewerId
        CurrentDecisionAttemptId
        ApprovedSnapshotId
        Status
        ConcurrencyToken
        UploadDocument()
        AssignReviewer()
        SubmitForReview()
        Approve()
        ReturnForRevision()
        CompleteDistribution()
    }
    class DraftDocument {
        FileName
        Content
    }
    class DocumentSnapshot {
        Version
        Content
        ContentHash
    }
    class DecisionAttempt {
        AttemptNumber
        Outcome
        ReturnReason
    }
    class Distribution {
        RecipientId
        ApprovedSnapshotId
    }
    class AuditEntry {
        Sequence
        Action
        Details
    }
    Submission "1" *-- "0..1" DraftDocument
    Submission "1" *-- "*" DocumentSnapshot
    Submission "1" *-- "*" DecisionAttempt
    Submission "1" *-- "0..1" Distribution
    Submission "1" *-- "1..*" AuditEntry
    DecisionAttempt "1" --> "1" DocumentSnapshot : reviews
    Distribution --> DocumentSnapshot : distributes
```

**Why `Submission` is the aggregate root.** Every rule involves its status: whether a draft may change, whether an attempt may be decided, whether distribution is allowed. Child entities have internal constructors and no public setters, so the only way to change anything is a method on `Submission` that checks the rules first.

**Why snapshots and attempts are separate.** A snapshot is *what was submitted*: bytes and metadata that never change. An attempt is *how it was judged*: it starts as pending and is decided once. Combined, they would be a record that is half immutable.

**Why the approved snapshot is stored explicitly.** It could be derived by searching for the approved attempt. An explicit reference makes the most important fact in the system visible, and lets the database protect it with a foreign key and a trigger.

**Large history, small load.** Commands never load old snapshots or audit entries. Counters on `Submission` provide the next version and sequence number. A repository method exists for each shape a command needs, such as `GetWithDraftAsync` or `GetWithPendingAttemptAsync`.

## 3. Workflow

```mermaid
stateDiagram-v2
    [*] --> Draft
    Draft --> Draft: upload, assign Reviewer
    Draft --> PendingReview: submit
    PendingReview --> Approved: approve
    PendingReview --> ReturnedForRevision: return
    ReturnedForRevision --> ReturnedForRevision: upload, assign Reviewer
    ReturnedForRevision --> PendingReview: resubmit
    Approved --> Completed: distribute
    Completed --> [*]
```

`SubmissionStateMachine` is a table of these nine transitions. Anything missing from the table is rejected, so a new status or action is closed until someone adds it.

`Submission` consults the table on every change, so no caller can skip the check. The details endpoint uses the same table to list the available actions, which is why it is a small shared class in `Services`.

**Why not a generic workflow engine.** The assignment fixes the steps and their order. Configurable steps would need definition tables, a rule language and migration of running workflows, all to support something that must not happen.

## 4. Submitting for review

```mermaid
sequenceDiagram
    actor Alice
    participant API
    participant Handler as SubmitForReviewCommandHandler
    participant Auth as Authorization
    participant Sub as Submission
    participant DB as PostgreSQL
    Alice->>API: POST /submissions/{id}/submit
    API->>Handler: SubmitForReviewCommand, sent through MediatR
    Handler->>DB: load submission with draft (one statement)
    Handler->>Auth: may Alice submit this one?
    Auth->>DB: is Alice an Editor in this country now?
    Handler->>DB: is the Reviewer still eligible?
    Handler->>Sub: SubmitForReview()
    Sub->>Sub: check rules, create snapshot, attempt and audit entry
    Handler->>DB: SaveChanges
    Note over DB: BEGIN<br/>INSERT snapshot, attempt, audit entry<br/>UPDATE submission WHERE token = old token<br/>COMMIT
    API-->>Alice: 200 with the new attempt ID
```

### Snapshot versions

```mermaid
flowchart LR
    D1["Draft: file A"] -->|submit| S1["Snapshot 1 (A)"] --- A1["Attempt 1: returned"]
    D1 -->|replace| D2["Draft: file B"]
    D2 -->|resubmit| S2["Snapshot 2 (B)"] --- A2["Attempt 2: approved"]
    S2 --> P["ApprovedSnapshotId"]
    S2 --> X["Distribution"]
```

A snapshot copies the bytes. Replacing the draft later cannot reach them.

## 5. Immutable history

Three layers protect snapshots, decisions, distributions and audit entries:

1. **Model.** No public setters, no exposed arrays, no update or delete endpoints.
2. **Persistence.** `SubmissionDbContext` refuses to save a changed or deleted history record.
3. **Database.** Triggers reject `UPDATE`, `DELETE` and `TRUNCATE`. A decision attempt may be updated once, from pending to decided. The approved snapshot reference cannot change once set.

The first two stop mistakes in this application. Only the third stops someone with a SQL console, and a database owner can still disable triggers. In production the application would connect with a role that does not own the tables.

Each snapshot also stores a SHA-256 hash, which is verified on every download. A hash *detects* a change; it does not *prevent* one.

## 6. Authorization

Authentication establishes who is calling. Authorization asks three questions, and all must be answered with yes:

| Question | Answered by |
|---|---|
| Is the user this submission's Editor, or its assigned Reviewer? | `SubmissionAuthorizationHandler` |
| Does the user hold the matching role **in this country, right now**? | The same handler, from the database |
| Does the workflow allow the action at this moment? | `Submission` |

**Why roles alone are not enough.** `[Authorize(Roles = "Reviewer")]` would let George approve a document assigned to Bob, and John approve one from another country. The decision depends on the resource, so it uses ASP.NET Core's resource-based authorization.

**Country isolation.**

- Lists apply the same rule inside the SQL query, never afterwards in memory.
- Snapshots are looked up by submission *and* snapshot ID, so an ID from another submission finds nothing.
- Submissions a user is not involved in look as if they did not exist.

The domain repeats the ownership and assignment checks. A future caller that forgets the handler still cannot act for someone else.

## 7. Concurrency

```mermaid
sequenceDiagram
    participant A as Request A (approve)
    participant DB as PostgreSQL
    participant B as Request B (return)
    A->>DB: read submission, token V1
    B->>DB: read submission, token V1
    A->>DB: write, expecting V1
    DB-->>A: committed, token is now V2
    B->>DB: write, expecting V1
    DB-->>B: conflict, everything rolled back
    Note over B: 409 concurrency_conflict
```

Every change gives the submission a new token, including changes that mainly touch a draft or an attempt. Unique indexes back this up: one audit sequence number, one attempt number and one pending attempt per submission, and one distribution. EF Core sends inserts before updates, so the losing request usually fails on one of those indexes before the token is compared. Both cases return the same `409`.

**Why optimistic.** Two people rarely act on the same submission in the same instant. When they do, the loser should look at the new state rather than wait for a lock and continue. For the same reason nothing is retried automatically.

**Stale decisions.** A token protects against requests that overlap. It does not help when a Reviewer approves from a page opened an hour ago. Approve and return therefore name the attempt that was reviewed, and fail if a newer one exists. The approved snapshot comes from that attempt, never from the client.

Three terms that are easily confused:

- **Atomicity**: all writes of one request happen, or none.
- **Optimistic concurrency**: of two requests based on the same state, only one wins.
- **Idempotency**: repeating a request has no further effect. Assigning the same Reviewer twice behaves this way. Submitting twice does not; the second request gets a `409`.

## 8. Transactions and audit

```mermaid
flowchart TB
    subgraph TX["One SaveChanges = one transaction"]
        S["Submission: status, token"]
        C["Snapshot, attempt or distribution"]
        E["Audit entry"]
    end
    TX -->|all succeed| OK["Committed"]
    TX -->|any fails| RB["Nothing is stored"]
```

Each command calls `SaveChangesAsync` exactly once, and repositories never save. The aggregate creates the audit entry itself, so an action and its entry cannot be separated. Tests make PostgreSQL fail individual inserts and check that nothing else was stored.

**Why this is not event sourcing.** `Submissions` is the source of truth for current state. `AuditEntries` describes what happened and is never replayed. Event sourcing would add projections, event versioning and replay in exchange for time travel nobody asked for.

Application logs are separate. They include rejected requests and faults, and may be deleted; the audit trail may not.

## 9. Database

```mermaid
erDiagram
    Countries ||--o{ UserCountryRoles : "scopes"
    Users ||--o{ UserCountryRoles : "holds"
    Countries ||--o{ Recipients : "has"
    Countries ||--o{ Submissions : "owns"
    Users ||--o{ Submissions : "edits, reviews"
    Submissions ||--o| DraftDocuments : "working copy"
    Submissions ||--o{ DocumentSnapshots : "versions"
    Submissions ||--o{ DecisionAttempts : "rounds"
    DocumentSnapshots ||--|| DecisionAttempts : "reviewed in"
    Submissions ||--o| Distributions : "completed by"
    Recipients ||--o{ Distributions : "receives"
    DocumentSnapshots ||--o{ Distributions : "approved version"
    Submissions ||--|{ AuditEntries : "history"
```

| Constraint | Purpose |
|---|---|
| Composite foreign keys on (`SubmissionId`, `Id`) | An attempt, approval, distribution or audit entry cannot point at another submission's snapshot |
| Partial unique index on pending attempts | At most one open review per submission |
| Unique `Distributions.SubmissionId` | At most one distribution |
| Unique (`SubmissionId`, `Version`), (`SubmissionId`, `AttemptNumber`), (`SubmissionId`, `Sequence`) | No duplicate versions, attempts or audit positions; also serve the ordered history queries |
| Check constraints | Status matches its references, outcome matches its fields, the Reviewer is not the Editor, the stored size is the real size |
| `ON DELETE RESTRICT` everywhere | Nothing disappears through a cascade |

The indexes on `Submissions` start with `EditorId`, `AssignedReviewerId` and `CountryId`, each followed by `Status`. They serve the list endpoint.

### Documents in the database

With files up to 10 MB and modest volume, `bytea` keeps a document and its workflow state in one transaction and needs no extra infrastructure. Lists and commands that do not need the content never read it.

Object storage, such as Azure Blob Storage, becomes the better choice when documents dominate the size of the database and its backups, or when files grow too large to hold in memory. The price is losing the shared transaction. A workable design:

1. Upload to a new, never reused key, with immutability enabled on the container.
2. Commit the database row with the key and hash.
3. If step 2 fails, the object is orphaned. A periodic job deletes objects that no row references after a safe delay.

That order matters. An unused object is harmless, while a row pointing at a missing document is not. Both steps can be retried, because the key is new each time and the hash proves the content.

## 10. Patterns used

| Pattern | Where | Problem it solves | Alternative and trade-off |
|---|---|---|---|
| Vertical slices | `Contracts` and `Integrations` | A feature is changed in one place | One project per layer; more ceremony than this size needs |
| Public contracts, internal implementation | `Submissions.Contracts`, `Submissions` | Callers depend on messages, not on code | Public handlers and entities; nothing would stop shortcuts |
| Aggregate root | `Submission` | One guarded entrance to all workflow changes | Services over plain entities; rules would spread |
| State machine | `SubmissionStateMachine` | Allowed transitions are readable in one place | The State pattern or a library; more code for nine transitions |
| Repository | `SubmissionRepository` | Names what each command loads | `DbContext` in handlers; loading rules would be repeated |
| Unit of work | `SubmissionDbContext` as `IUnitOfWork` | One commit per command | A separate wrapper class would add nothing |
| CQRS, in code only | `Contracts/Commands`, `Contracts/Queries` | Commands load aggregates, queries project to DTOs | Separate read databases bring replication delay without a scaling need |
| Mediator | `IMediator` in the controllers, `IRequestHandler` in `Integrations` | Controllers do not depend on 16 handler classes | Injecting each handler; `SubmissionsController` alone would need ten |
| Options | `DatabaseOptions` | Typed settings, checked at startup | Reading `IConfiguration` directly fails later, at first use |
| Validated value object | `DocumentFile` | Holding one proves the file passed every check | Validation in the controller can be forgotten |

MediatR is pinned to 12.5.0, the last release under Apache 2.0; later versions changed the license. Only its request and handler interfaces are used, so replacing it would be a small, mechanical change.

## 11. Towards production

- **Identity:** JWT bearer tokens from an identity provider. Only `InfrastructureExtensions.AddAuthentication` changes.
- **Uploads:** malware scanning before a draft can be submitted; object storage at volume.
- **Database:** a least-privilege role for the application, migrations as a deployment step, encryption at rest, tested backups.
- **Operations:** OpenTelemetry traces and metrics, alerts on integrity failures and on the rate of `409`, rate limiting at the gateway.
- **Product:** transfer of ownership when an Editor leaves, `If-Match` on Editor actions, retention rules for old documents.
