# Country Document Submission API

REST API for country document submissions with a fixed two-step workflow:

1. **Country Decision.** An Editor uploads a document, picks a Reviewer and submits it. The Reviewer approves it or returns it for revision.
2. **Country Distribution.** After approval, the Editor picks a recipient and the step is recorded as complete.

Each submission for review creates an immutable document snapshot. All workflow actions are recorded in an audit trail.

## Contents

- [Technology and architecture](#technology-and-architecture)
- [Running the application](#running-the-application)
- [Running the tests](#running-the-tests)
- [Authentication](#authentication)
- [Endpoints](#endpoints)
- [Postman](#postman)
- [Example with curl](#example-with-curl)
- [Assumptions](#assumptions)
- [Trade-offs](#trade-offs)
- [Limitations](#limitations)
- [Solution structure](#solution-structure)

## Technology and architecture

- .NET 10 (LTS), ASP.NET Core Web API, Entity Framework Core, PostgreSQL
- Vertical Slice Architecture with the CQRS pattern, implemented with MediatR
- Rich domain model with an aggregate root and an explicit state machine
- Resource-based authorization scoped by country
- Optimistic concurrency and transactional audit trail
- xUnit, `WebApplicationFactory` and Testcontainers
- Docker Compose, OpenAPI and Swagger UI

Details are in [docs/architecture.md](docs/architecture.md).

## Running the application

Requires Docker.

```bash
docker compose up --build
```

- Swagger UI: <http://localhost:8080/swagger>
- Health check: <http://localhost:8080/health>

Migrations and demo data are applied at startup. On the first start EF Core logs a failed query on `__EFMigrationsHistory`, which can be ignored.

To run the API outside Docker, install the .NET 10 SDK and start only the database in Docker:

```bash
docker compose up -d postgres
dotnet run --project src/Api/CountrySubmission.Api
```

`docker compose down -v` stops the containers and deletes the data.

## Running the tests

```bash
dotnet test                                              # all tests, requires Docker
dotnet test --project tests/CountrySubmission.UnitTests  # unit tests only
```

Integration tests run against PostgreSQL in a container started by Testcontainers. They cover the workflow, authorization, concurrency, transaction rollback and protection of the history.

## Authentication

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

## Endpoints

| Method and path | Who | What |
|---|---|---|
| `POST /submissions` | Editor of the country | Create a draft |
| `GET /submissions` | Anyone signed in | Your own or assigned submissions; `countryId`, `status`, `page`, `pageSize` |
| `GET /submissions/{id}` | Owner, assigned Reviewer | State, distribution and the actions available to you |
| `PUT /submissions/{id}/document` | Owner | Upload or replace the draft (multipart field `file`) |
| `GET /submissions/{id}/document` | Owner | Download the draft |
| `GET /countries/{id}/reviewers` | Editor of the country | Reviewers you can assign |
| `PUT /submissions/{id}/reviewer` | Owner | Assign or change the Reviewer |
| `POST /submissions/{id}/submit` | Owner | Submit or resubmit for review |
| `POST /submissions/{id}/approve` | Assigned Reviewer | Approve the current attempt |
| `POST /submissions/{id}/return` | Assigned Reviewer | Return the current attempt with a reason |
| `GET /countries/{id}/recipients` | Editor of the country | Recipients you can select |
| `POST /submissions/{id}/distribution` | Owner | Select the recipient and complete |
| `GET /submissions/{id}/snapshots` | Owner, assigned Reviewer | Submitted versions, without content |
| `GET /submissions/{id}/snapshots/{snapshotId}/content` | Owner, assigned Reviewer | Download one version |
| `GET /submissions/{id}/decision-attempts` | Owner, assigned Reviewer | Review rounds and outcomes |
| `GET /submissions/{id}/audit` | Owner, assigned Reviewer | Audit trail; `page`, `pageSize` |

Errors follow RFC 9457 Problem Details with a machine-readable `code`, for example `invalid_workflow_transition`.

## Postman

Import [postman/CountryDocumentSubmission.postman_collection.json](postman/CountryDocumentSubmission.postman_collection.json) into Postman. IDs are passed between requests automatically.

| Folder | Use |
|---|---|
| 1. Switch user | Select the current user |
| 2. Requests as the current user | All endpoints |
| 3. Complete workflow | Automated run of the full process |
| 4. Rules that must hold | Automated checks of rejected requests |

## Example with curl

Run this from the repository root in Bash (Git Bash works on Windows), with the API running.

<!-- example:start -->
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
<!-- example:end -->

## Assumptions

**Access**

1. Only the Editor who created a submission can change, submit or distribute it.
2. A user can have different roles in different countries, or both roles in one country.
3. A user cannot review their own submission.
4. The Reviewer's role is checked on assignment, on submission and on decision.
5. A submission is visible to its Editor and to the currently assigned Reviewer. Reviewers do not see the draft.
6. Reading another user's submission returns `404`. Changing it returns `403`.

**Workflow**

7. The Reviewer can be changed in Draft and ReturnedForRevision.
8. The document is locked during review and after approval.
9. A reason is required when a submission is returned.
10. Every submission for review creates a new snapshot, including when the file is the same.
11. Approve and return requests contain the ID of the reviewed attempt.

**Distribution**

12. Recipients are separate records and belong to one country.
13. A submission has one recipient, from its own country.

**Documents and audit**

14. Supported formats are PDF and DOCX, up to 10 MB.
15. The audit trail contains successful actions.
16. All times are in UTC.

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
- A submission cannot be transferred to another Editor
- A submission in review cannot be withdrawn or reassigned if the Reviewer is unavailable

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

### Settings

The `Database` section in `appsettings.json` can be overridden with environment variables, for example `Database__ConnectionString`.

| Setting | Default | Development |
|---|---|---|
| `ConnectionString` | none, required | local PostgreSQL |
| `ApplyMigrationsOnStartup` | `false` | `true` |
| `SeedDemoData` | `false` | `true` |

### Migrations

Migrations are applied at startup in Development. To create or apply them manually:

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/Application/CountrySubmission.Submissions --output-dir Infrastructure/Data/Migrations
dotnet ef database update --project src/Application/CountrySubmission.Submissions \
  --connection "Host=localhost;Port=5433;Database=country_submissions;Username=postgres;Password=local-development-only"
```

New migration classes should be changed from `public` to `internal`.
