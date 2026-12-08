# Requirements traceability

Each explicit requirement of the assignment, where it is implemented, and which tests prove it. Paths are relative to `src/CountrySubmission.*`. All items are implemented.

| Requirement | Implementation | Endpoint | Tests |
|---|---|---|---|
| .NET LTS, ASP.NET Core, C# | `Directory.Build.props` (`net10.0`) | | Whole suite |
| Relational database, fictional data | `Infrastructure/Persistence`, `DemoData.cs` | | `HostingTests.Migrations_match_the_model`, `Demo_data_can_be_seeded_repeatedly` |
| Two roles, access scoped by country | `Api/Authorization/*`, `Domain/Entities/UserCountryRole.cs` | All | `AuthorizationTests` |
| Editor creates a submission | `CreateSubmission.cs` | `POST /submissions` | `WorkflowRuleTests.Creating_returns_201…`, `AuthorizationTests.Only_editors_of_the_country…` |
| Fixed two-step workflow | `Domain/Workflow/SubmissionStateMachine.cs` | | `WorkflowTransitionTests` (every status × action) |
| Document upload | `UploadDocument.cs`, `DocumentFile.cs`, `DocumentFormat.cs` | `PUT /submissions/{id}/document` | `DocumentTests` (unit and integration) |
| Editor selects an eligible Reviewer | `AssignReviewer.cs`, `GetEligibleReviewers.cs` | `GET /countries/{id}/reviewers`, `PUT /submissions/{id}/reviewer` | `WorkflowRuleTests.Only_reviewers_of_the_same_country…` |
| Only Editors may submit | `SubmissionAuthorizationHandler.cs`, `Submission.SubmitForReview` | `POST /submissions/{id}/submit` | `AuthorizationTests.Only_the_owning_editor_can_change_submit_or_distribute` |
| Only the assigned Reviewer, authorized for the country, may approve or return | `SubmissionAuthorizationHandler.cs`, `Submission.Approve`, `Submission.ReturnForRevision` | `POST …/approve`, `POST …/return` | `AuthorizationTests.Only_the_assigned_reviewer_can_decide`, `Revoking_the_reviewer_role_takes_effect_immediately` |
| Each submission creates an immutable snapshot | `DocumentSnapshot.cs`, migration `EnforceImmutableHistory` | `POST …/submit` | `HistoryProtectionTests`, `DocumentTests.Snapshot_content_cannot_be_changed…` |
| Revise and resubmit; earlier submissions stay in history | `Submission.SubmitForReview` | `GET …/snapshots`, `GET …/decision-attempts` | `EndToEndWorkflowTests`, `SubmissionTests.Revising_the_draft_leaves_earlier…` |
| The approved step keeps the approved snapshot | `Submission.ApprovedSnapshotId`, trigger `TR_Submissions_KeepApprovedSnapshot` | `GET /submissions/{id}` | `WorkflowRuleTests.Client_cannot_choose_the_approved_snapshot`, `HistoryProtectionTests` |
| Distribution after approval; recipient selected; step recorded as complete | `CompleteDistribution.cs`, `Distribution.cs` | `GET /countries/{id}/recipients`, `POST …/distribution` | `WorkflowRuleTests.Distribution_is_possible_only_after_approval…`, `Recipient_must_exist…` |
| Audit trail retrievable through the API | `AuditEntry.cs`, `GetAuditHistory.cs` | `GET …/audit` | `EndToEndWorkflowTests`, `ListAndAuditTests`, `TransactionTests` |
| Simplified authentication, enforced authorization | `Api/Authentication/*`, `Api/Authorization/*` | All | `AuthorizationTests.Every_endpoint_except_health_requires_authentication`, `Header_authentication_cannot_start_outside_development` |
| Automated tests for important behavior | `tests/` | | `dotnet test` |
| README with run instructions, assumptions and trade-offs | `README.md` | | The example was executed as written |
| Optional: UI | Not included | | |
| Optional: AI-assisted preparation sketch | Not included | | |
