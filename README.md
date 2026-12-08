# Country Document Submission API

REST API for country document submissions with a fixed two-step workflow:

1. **Country Decision.** An Editor uploads a document, picks a Reviewer and submits it. The Reviewer approves it or returns it for revision.
2. **Country Distribution.** After approval, the Editor picks a recipient and the step is recorded as complete.

Each submission for review creates an immutable document snapshot. All workflow actions are recorded in an audit trail.

## Contents

- [Architecture overview](#architecture-overview)
- [Solution structure](#solution-structure)
- [Assumptions](#assumptions)
- [Getting started](#getting-started)
  - [Prerequisites](#prerequisites)
  - [Run with Docker](#run-with-docker)
  - [Run locally](#run-locally)
  - [Configuration](#configuration)
  - [Database migrations](#database-migrations)
- [Authentication and demo users](#authentication-and-demo-users)
- [API endpoints](#api-endpoints)
- [Testing](#testing)
  - [Unit and integration tests](#unit-and-integration-tests)
  - [Manual testing with Postman](#manual-testing-with-postman)
  - [Automated testing with Postman](#automated-testing-with-postman)
  - [Testing with curl](#testing-with-curl)
- [Trade-offs](#trade-offs)
- [Limitations](#limitations)
- [Bonus: AI-assisted document preparation](#bonus-ai-assisted-document-preparation)

## Architecture overview

- .NET 10 (LTS), ASP.NET Core Web API, Entity Framework Core, PostgreSQL
- Vertical Slice Architecture with the CQRS pattern, implemented with MediatR
- Rich domain model with an aggregate root and an explicit state machine
- Resource-based authorization scoped by country
- Optimistic concurrency and transactional audit trail
- xUnit, `WebApplicationFactory` and Testcontainers
- Docker Compose, OpenAPI and Swagger UI

Details are in [docs/architecture.md](docs/architecture.md).

## Solution structure

```text
src/
  Api/
    CountrySubmission.Api                      REST API and composition root
  Application/
    CountrySubmission.Submissions              Domain model, handlers, persistence
    CountrySubmission.Submissions.Contracts    Commands, queries, DTOs
  Common/
    CountrySubmission.Common.Configuration     Strongly typed configuration
    CountrySubmission.Common.Infrastructure    Cross-cutting concerns
tests/
  CountrySubmission.UnitTests
  CountrySubmission.IntegrationTests
```

Requirements are mapped to code and tests in [docs/requirements-traceability.md](docs/requirements-traceability.md).

## Assumptions

The assignment leaves several questions open. The implementation is based on the following assumptions.

### Key assumptions

| Open question | Assumption | Implementation |
|---|---|---|
| Who owns a submission: one Editor or the country team? | The country team. Any Editor of the country can continue the work of a colleague | Editors are authorized by country. The audit trail records who performed each action |
| Who can review a submission when a user has both roles? | Only a user who has not worked on it (separation of duties) | Contributors are stored with the submission and cannot be assigned as Reviewer. The assigned Reviewer cannot edit |
| What happens when the Reviewer is unavailable? | An Editor can withdraw the submission from review and assign another Reviewer | `POST /submissions/{id}/withdraw` returns it to Draft. The attempt and its snapshot stay in the history as Withdrawn |
| What happens when a user loses a role? | The change applies immediately | Roles are checked on every request, and the Reviewer's role again on submission |
| Which version does a decision apply to? | Only the current one. A decision on an outdated version is rejected | Approve and return require the ID of the current decision attempt |

### Other assumptions

**Access**

- A user can have different roles in different countries.
- A submission is visible to the Editors of its country and to the assigned Reviewer. Reviewers do not see the draft.
- Reading a submission without access returns `404`. Changing it returns `403`.

**Workflow**

- The document is locked during review and after approval.
- The Reviewer can be changed in Draft and ReturnedForRevision.
- A reason is required when a submission is returned.
- Every submission for review creates a new snapshot, including when the file is the same.
- A submission has one recipient, from its own country. Recipients are not application users.

**Documents and audit**

- Supported formats are PDF and DOCX, up to 10 MB.
- The audit trail contains successful actions. All times are in UTC.

## Getting started

### Prerequisites

- Docker
- .NET 10 SDK, for running the API or the tests outside Docker
- Postman, optional

### Run with Docker

```bash
docker compose up --build
```

- Swagger UI: <http://localhost:8080/swagger>
- Health check: <http://localhost:8080/health>

Migrations and demo data are applied at startup. On the first start EF Core logs a failed query on `__EFMigrationsHistory`, which can be ignored.

`docker compose down -v` stops the containers and deletes the data.

### Run locally

Start the database in Docker and the API with the .NET CLI:

```bash
docker compose up -d postgres
dotnet run --project src/Api/CountrySubmission.Api
```

### Configuration

The `Database` section in `appsettings.json` can be overridden with environment variables, for example `Database__ConnectionString`.

| Setting | Default | Development |
|---|---|---|
| `ConnectionString` | none, required | local PostgreSQL |
| `ApplyMigrationsOnStartup` | `false` | `true` |
| `SeedDemoData` | `false` | `true` |

### Database migrations

Migrations are applied at startup in Development. To create or apply them manually:

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/Application/CountrySubmission.Submissions --output-dir Infrastructure/Data/Migrations
dotnet ef database update --project src/Application/CountrySubmission.Submissions \
  --connection "Host=localhost;Port=5433;Database=country_submissions;Username=postgres;Password=local-development-only"
```

New migration classes should be changed from `public` to `internal`.

## Authentication and demo users

Local development uses a custom authentication handler that identifies the user by the `X-User-Id` header. Roles and countries are read from the database. This scheme is available only in the Development and test environments.

| User | ID | Roles |
|---|---|---|
| Alice | `20000000-0000-0000-0000-000000000001` | BG Editor |
| Bob | `20000000-0000-0000-0000-000000000002` | BG Reviewer |
| George | `20000000-0000-0000-0000-000000000003` | BG Reviewer |
| Maria | `20000000-0000-0000-0000-000000000004` | DE Editor |
| John | `20000000-0000-0000-0000-000000000005` | DE Reviewer |
| Elena | `20000000-0000-0000-0000-000000000006` | BG Editor, BG Reviewer, DE Reviewer |

Countries: BG `10000000-0000-0000-0000-000000000001`, DE `10000000-0000-0000-0000-000000000002`.

## API endpoints

| Endpoint | Role | Description |
|---|---|---|
| `POST /submissions` | Editor | Create a draft |
| `GET /submissions` | Editor, Reviewer | List accessible submissions. Filters: `countryId`, `status`, `page`, `pageSize` |
| `GET /submissions/{id}` | Editor, assigned Reviewer | Get a submission with its state and available actions |
| `PUT /submissions/{id}/document` | Editor | Upload or replace the draft (multipart field `file`) |
| `GET /submissions/{id}/document` | Editor | Download the draft |
| `GET /countries/{id}/reviewers` | Editor | List eligible Reviewers |
| `PUT /submissions/{id}/reviewer` | Editor | Assign or change the Reviewer |
| `POST /submissions/{id}/submit` | Editor | Submit or resubmit for review |
| `POST /submissions/{id}/approve` | Assigned Reviewer | Approve the current attempt |
| `POST /submissions/{id}/return` | Assigned Reviewer | Return the current attempt with a reason |
| `POST /submissions/{id}/withdraw` | Editor | Withdraw from review |
| `GET /countries/{id}/recipients` | Editor | List available recipients |
| `POST /submissions/{id}/distribution` | Editor | Select a recipient and complete the distribution |
| `GET /submissions/{id}/snapshots` | Editor, assigned Reviewer | List submitted document versions |
| `GET /submissions/{id}/snapshots/{snapshotId}/content` | Editor, assigned Reviewer | Download a document version |
| `GET /submissions/{id}/decision-attempts` | Editor, assigned Reviewer | List review rounds and outcomes |
| `GET /submissions/{id}/audit` | Editor, assigned Reviewer | Get the audit trail. Filters: `page`, `pageSize` |

Access is always limited to the country of the submission. Errors follow RFC 9457 Problem Details with a machine-readable `code`, for example `invalid_workflow_transition`.

## Testing

### Unit and integration tests

```bash
dotnet test                                              # all tests, requires Docker
dotnet test --project tests/CountrySubmission.UnitTests  # unit tests only
```

Integration tests run against PostgreSQL in a container started by Testcontainers. They cover the workflow, authorization, concurrency, transaction rollback and protection of the history.

### Manual testing with Postman

1. Start the application.
2. In Postman select **Import** and choose [postman/CountryDocumentSubmission.postman_collection.json](postman/CountryDocumentSubmission.postman_collection.json).

To change the user, send the request with that name in folder **1. Switch user**. Then send the listed request from folder **2. Requests as the current user**. IDs are filled in automatically.

| Step | User | Request in folder 2 | Expected result |
|---|---|---|---|
| 1 | Alice | Submissions / Create submission | `201`, status Draft |
| 2 | Alice | Country decision / Upload document (generated PDF) | `200`, status Draft |
| 3 | Alice | Country decision / Assign Reviewer | `200`, Bob is the Reviewer |
| 4 | Alice | Country decision / Submit or resubmit for review | `200`, status PendingReview |
| 5 | George | Country decision / Approve | `403`, George is not the assigned Reviewer |
| 6 | Bob | Country decision / Return for revision | `200`, status ReturnedForRevision |
| 7 | Elena | Country decision / Upload document (generated PDF) | `200`, an Editor from the same country continues the work |
| 8 | Elena | Country decision / Submit or resubmit for review | `200`, status PendingReview |
| 9 | Bob | Country decision / Approve | `200`, status Approved |
| 10 | Alice | Country distribution / Complete distribution | `200`, status Completed |
| 11 | Alice | History / List snapshots | Two versions, the second with `isApproved: true` |
| 12 | Alice | History / Read audit trail | Nine actions with user, time and status change |

To upload your own document, use **Upload document (select a file in Body first)** and choose the file in the **Body** tab before sending.

If the Reviewer is unavailable after step 4 or 8, Alice can send **Withdraw from review**. The status returns to Draft and another Reviewer can be assigned.

### Automated testing with Postman

Right-click a folder, select **Run** and start the run. All tests should pass.

- **3. Complete workflow**: the full process from creation to distribution
- **4. Rules that must hold**: rejected requests, such as missing permissions and invalid transitions

### Testing with curl

The script runs the complete workflow. Run it from the repository root in Bash (Git Bash on Windows) while the application is running.

```bash
API=http://localhost:8080
BG=10000000-0000-0000-0000-000000000001
ALICE="X-User-Id: 20000000-0000-0000-0000-000000000001"
BOB="X-User-Id: 20000000-0000-0000-0000-000000000002"
JSON="Content-Type: application/json"
field() { grep -o "\"$1\":\"[^\"]*\"" | head -1 | cut -d'"' -f4; }   # first value of a JSON field

# 1. Create a submission
ID=$(curl -s -X POST $API/submissions -H "$ALICE" -H "$JSON" -d "{\"countryId\":\"$BG\"}" | field id)

# 2. Upload a document
curl -s -X PUT $API/submissions/$ID/document -H "$ALICE" -F "file=@docs/samples/decision-v1.pdf"; echo

# 3. List eligible Reviewers
curl -s $API/countries/$BG/reviewers -H "$ALICE"; echo

# 4. Assign Bob
curl -s -X PUT $API/submissions/$ID/reviewer -H "$ALICE" -H "$JSON" \
  -d '{"reviewerId":"20000000-0000-0000-0000-000000000002"}'; echo

# 5. Submit for review (creates snapshot 1)
ATTEMPT=$(curl -s -X POST $API/submissions/$ID/submit -H "$ALICE" | field currentDecisionAttemptId)

# 6. Bob returns it
curl -s -X POST $API/submissions/$ID/return -H "$BOB" -H "$JSON" \
  -d "{\"decisionAttemptId\":\"$ATTEMPT\",\"reason\":\"Required information is missing.\"}"; echo

# 7. Replace the draft
curl -s -X PUT $API/submissions/$ID/document -H "$ALICE" -F "file=@docs/samples/decision-v2.pdf"; echo

# 8. Resubmit (creates snapshot 2)
ATTEMPT=$(curl -s -X POST $API/submissions/$ID/submit -H "$ALICE" | field currentDecisionAttemptId)

# 9. Bob approves the current attempt
curl -s -X POST $API/submissions/$ID/approve -H "$BOB" -H "$JSON" -d "{\"decisionAttemptId\":\"$ATTEMPT\"}"; echo

# 10. List recipients
curl -s $API/countries/$BG/recipients -H "$ALICE"; echo

# 11. Complete the distribution
curl -s -X POST $API/submissions/$ID/distribution -H "$ALICE" -H "$JSON" \
  -d '{"recipientId":"30000000-0000-0000-0000-000000000001"}'; echo

# 12. Both versions are still in the history
curl -s $API/submissions/$ID/snapshots -H "$ALICE"; echo

# 13. Download version 1, exactly as it was submitted
SNAPSHOT=$(curl -s $API/submissions/$ID/snapshots -H "$ALICE" | field id)
curl -s $API/submissions/$ID/snapshots/$SNAPSHOT/content -H "$ALICE" | cmp - docs/samples/decision-v1.pdf && echo "identical"

# 14. Read the audit trail
curl -s $API/submissions/$ID/audit -H "$ALICE"; echo
```

## Trade-offs

| Decision | Trade-off |
|---|---|
| Documents stored in PostgreSQL | Atomic commit with the workflow state. Larger database and backups |
| Optimistic concurrency control | No database locks between requests. Clients have to handle `409 Conflict` |
| Explicit state machine | Strongly typed and testable. A new step requires a code change |
| Public contracts with internal implementation | Low coupling between the API and the application. An additional project |
| Roles resolved from the database on each request | Role changes apply immediately. Additional queries per request |
| CQRS with a single database | Strong consistency. Reads and writes scale together |
| MediatR 12.5.0 | Last version under the Apache 2.0 license. No new features |

## Limitations

- No production authentication
- No malware scanning of uploaded files
- Documents are loaded in memory during upload and download
- No notification when two Editors replace the same draft one after the other; the last upload is used and both are audited

## Bonus: AI-assisted document preparation

A concept for a tool that helps Editors prepare decision documents from existing PDF and DOCX files is described in [docs/ai-assisted-preparation.md](docs/ai-assisted-preparation.md).
