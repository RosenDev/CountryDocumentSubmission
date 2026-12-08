# Country Document Submission API

A backend for submitting country documents through a fixed, two-step process:

1. **Country Decision.** An Editor uploads a document, picks a Reviewer and submits it. The Reviewer approves it or returns it for revision.
2. **Country Distribution.** After approval, the Editor picks a recipient and the step is recorded as complete.

Every submission for review freezes the document into an immutable snapshot. Every action is written to an audit trail in the same transaction.

Built with .NET 10 (LTS), ASP.NET Core, EF Core and PostgreSQL. Tested with xUnit and Testcontainers.

## Run it

You need Docker.

```bash
docker compose up --build
```

- Swagger UI: <http://localhost:8080/swagger>
- Health check: <http://localhost:8080/health>

The API applies migrations and adds demo data when it starts. On the very first start EF Core logs one failed query against `__EFMigrationsHistory`; it is checking whether the table exists.

To run the API outside Docker you also need the .NET SDK, version 10 or later, and the .NET 10 runtime:

```bash
docker compose up -d postgres
dotnet run --project src/CountrySubmission.Api
```

`docker compose down -v` removes everything, including the data.

## Run the tests

```bash
dotnet test                                              # everything; Docker must be running
dotnet test --project tests/CountrySubmission.UnitTests  # domain rules only; no Docker needed
```

The integration tests start their own PostgreSQL container and apply the real migrations. They cover the API over HTTP, authorization, forced race conditions, rollback after database failures, and attempts to rewrite history with plain SQL.

## Who you are

Authentication is simplified for local use: send a user's ID in the `X-User-Id` header. The header carries an identity and nothing else. Roles and countries always come from the database. The API refuses to start in any environment other than Development or the test environment, so this cannot reach production by accident.

| User | ID | Roles |
|---|---|---|
| Alice | `20000000-0000-0000-0000-000000000001` | BG Editor |
| Bob | `20000000-0000-0000-0000-000000000002` | BG Reviewer |
| George | `20000000-0000-0000-0000-000000000003` | BG Reviewer |
| Maria | `20000000-0000-0000-0000-000000000004` | DE Editor |
| John | `20000000-0000-0000-0000-000000000005` | DE Reviewer |
| Elena | `20000000-0000-0000-0000-000000000006` | BG Editor, BG Reviewer, DE Reviewer |

Countries: BG `10000000-0000-0000-0000-000000000001`, DE `10000000-0000-0000-0000-000000000002`. All people and organisations are fictional.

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

Errors are RFC 9457 problem details with a stable `code`, for example `invalid_workflow_transition` or `concurrency_conflict`. `400` means the request is wrong by itself. `409` means the request is fine but the current state does not allow it.

## Complete example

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

The assignment leaves these points open. This is how I filled the gaps.

**People and access**

1. Only the Editor who created a submission may change, submit or distribute it, and only while still an Editor in that country.
2. A user may hold different roles in different countries, or both roles in one.
3. Nobody reviews their own submission, even with both roles.
4. A Reviewer must be eligible when assigned, when the document is submitted, and when deciding. A revoked role takes effect immediately.
5. Read access belongs to the owner and the *currently* assigned Reviewer. A newly assigned Reviewer sees the full history; a replaced one loses access. Reviewers see snapshots, never the working draft.
6. Reading a submission you are not involved in returns `404`, so its existence stays hidden. Trying to change it returns `403`. IDs are random enough that this reveals nothing useful.

**Workflow**

7. The Reviewer can be changed only in Draft or ReturnedForRevision. Assigning the same Reviewer again changes nothing and is not audited.
8. A document under review is locked. Approved and completed submissions cannot be revised.
9. A return needs a reason of up to 2,000 characters.
10. Every submission creates a new snapshot, even if the file has not changed.
11. Approve and return must name the decision attempt that was reviewed, so a stale request cannot approve a newer document.

**Distribution**

12. Recipients are separate records, not application users, and belong to one country.
13. A submission is distributed once, to one recipient in its own country. Nothing is sent.

**Documents and data**

14. PDF and DOCX up to 10 MB. The content is checked, not just the extension. Macro-enabled files are rejected.
15. Only successful actions are audited. Rejected requests go to the application log.
16. Snapshots, decisions and audit entries cannot be edited or deleted. All times are UTC.

## Design decisions

| Decision | Why | What it costs |
|---|---|---|
| One application, one database | A small workflow that needs strong consistency | Scales as a unit |
| `Submission` is the aggregate root with a fixed transition table | All rules are in one place; anything not in the table is rejected | A new step needs a code change, which is right for a fixed process |
| Snapshot and decision attempt are separate records | One is *what* was submitted, the other *how it was judged* | One more table |
| Authorization checks relation **and** role, per resource | "Is a Reviewer" does not answer "is *this* submission's Reviewer, in *this* country" | A few indexed lookups per request |
| Optimistic concurrency | Conflicts are rare and the loser must look again anyway | Clients must handle `409` |
| Audit entry created inside the aggregate | No action can be saved without its entry, or the other way round | None worth mentioning |
| Documents stored in PostgreSQL (`bytea`) | Document, state and audit commit together | Larger database and backups; object storage is better at volume |
| History protected by code **and** database triggers | Also stops a manual `UPDATE` | A database owner can still disable triggers |
| Commands and queries separated in code, same database | Lists never load document content; commands never load history | Some mapping code |

Left out on purpose: microservices, message brokers, event sourcing, a generic workflow engine, MediatR, generic repositories. None of them solves a problem this assignment has. The optional UI and the optional AI sketch are not included either; I focused on the backend.

[docs/architecture.md](docs/architecture.md) explains the design with diagrams. [docs/requirements-traceability.md](docs/requirements-traceability.md) maps each requirement to code and tests.

## Limitations

- There is no production authentication. It would be JWT bearer tokens from an identity provider such as Microsoft Entra ID; authorization would stay as it is.
- Uploaded files are not scanned for malware.
- A document is held in memory while it is uploaded, submitted or downloaded. That is fine at 10 MB, not at 1 GB.
- If an owner leaves, nobody can take over the submission. A real system would need a transfer action.
- `submit` always uses the latest saved draft. Two browser tabs of the same Editor could surprise each other; `If-Match` with the concurrency token would solve it.

## Solution structure

```text
src/CountrySubmission.Domain          Entities, workflow, document rules. No dependencies.
src/CountrySubmission.Application     One handler per command or query, and the interfaces they need.
src/CountrySubmission.Infrastructure  EF Core mappings, migrations, repositories, demo data.
src/CountrySubmission.Api             Controllers, authentication, authorization, error mapping.
tests/CountrySubmission.UnitTests
tests/CountrySubmission.IntegrationTests
```

### Migrations

Development applies them at startup. To create or apply them by hand:

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/CountrySubmission.Infrastructure --output-dir Migrations
dotnet ef database update --project src/CountrySubmission.Infrastructure \
  --connection "Host=localhost;Port=5433;Database=country_submissions;Username=postgres;Password=local-development-only"
```
