using System.ComponentModel.DataAnnotations;
using CountrySubmission.Application.Common;
using CountrySubmission.Application.Features.Audit;
using CountrySubmission.Application.Features.Distribution;
using CountrySubmission.Application.Features.Reviewers;
using CountrySubmission.Application.Features.Submissions;
using CountrySubmission.Application.Features.Submissions.Commands;
using CountrySubmission.Application.Features.Submissions.Queries;
using CountrySubmission.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace CountrySubmission.Api.Controllers;

[ApiController]
[Route("submissions")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class SubmissionsController : ControllerBase
{
    /// <summary>Create a submission in Draft. Editors only.</summary>
    [HttpPost]
    [ProducesResponseType<SubmissionSummary>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<SubmissionSummary>> Create(
        CreateSubmissionRequest request,
        [FromServices] CreateSubmissionHandler handler,
        CancellationToken cancellationToken)
    {
        var submission = await handler.HandleAsync(
            new CreateSubmissionCommand(request.CountryId!.Value),
            cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = submission.Id }, submission);
    }

    /// <summary>List the submissions you own as Editor or are assigned to as Reviewer, newest first.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<SubmissionSummary>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<SubmissionSummary>>> List(
        [FromServices] GetSubmissionsHandler handler,
        CancellationToken cancellationToken,
        [FromQuery] Guid? countryId = null,
        [FromQuery] SubmissionStatus? status = null,
        [FromQuery, Range(1, PageRequest.MaxNumber)] int page = 1,
        [FromQuery, Range(1, PageRequest.MaxSize)] int pageSize = PageRequest.DefaultSize) =>
        await handler.HandleAsync(
            new GetSubmissionsQuery(countryId, status, new PageRequest(page, pageSize)),
            cancellationToken);

    /// <summary>Get one submission, including the actions available to you right now.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<SubmissionDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SubmissionDetails>> Get(
        Guid id,
        [FromServices] GetSubmissionHandler handler,
        CancellationToken cancellationToken) =>
        await handler.HandleAsync(new GetSubmissionQuery(id), cancellationToken);

    /// <summary>Assign or change the Reviewer. Draft and ReturnedForRevision only.</summary>
    [HttpPut("{id:guid}/reviewer")]
    [ProducesResponseType<SubmissionSummary>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SubmissionSummary>> AssignReviewer(
        Guid id,
        AssignReviewerRequest request,
        [FromServices] AssignReviewerHandler handler,
        CancellationToken cancellationToken) =>
        await handler.HandleAsync(new AssignReviewerCommand(id, request.ReviewerId!.Value), cancellationToken);

    /// <summary>Submit, or resubmit after a return. Freezes the draft into a new immutable snapshot.</summary>
    [HttpPost("{id:guid}/submit")]
    [ProducesResponseType<SubmissionSummary>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SubmissionSummary>> Submit(
        Guid id,
        [FromServices] SubmitForReviewHandler handler,
        CancellationToken cancellationToken) =>
        await handler.HandleAsync(new SubmitForReviewCommand(id), cancellationToken);

    /// <summary>Approve the current decision attempt. Assigned Reviewer only.</summary>
    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType<SubmissionSummary>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SubmissionSummary>> Approve(
        Guid id,
        ApproveRequest request,
        [FromServices] ApproveSubmissionHandler handler,
        CancellationToken cancellationToken) =>
        await handler.HandleAsync(new ApproveSubmissionCommand(id, request.DecisionAttemptId!.Value), cancellationToken);

    /// <summary>Return the current decision attempt for revision, with a reason. Assigned Reviewer only.</summary>
    [HttpPost("{id:guid}/return")]
    [ProducesResponseType<SubmissionSummary>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SubmissionSummary>> Return(
        Guid id,
        ReturnRequest request,
        [FromServices] ReturnSubmissionHandler handler,
        CancellationToken cancellationToken) =>
        await handler.HandleAsync(
            new ReturnSubmissionCommand(id, request.DecisionAttemptId!.Value, request.Reason!),
            cancellationToken);

    /// <summary>Select the recipient and complete the distribution step. Approved submissions only.</summary>
    [HttpPost("{id:guid}/distribution")]
    [ProducesResponseType<SubmissionSummary>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SubmissionSummary>> CompleteDistribution(
        Guid id,
        CompleteDistributionRequest request,
        [FromServices] CompleteDistributionHandler handler,
        CancellationToken cancellationToken) =>
        await handler.HandleAsync(new CompleteDistributionCommand(id, request.RecipientId!.Value), cancellationToken);

    /// <summary>List every review round with its snapshot, Reviewer and outcome, oldest first.</summary>
    [HttpGet("{id:guid}/decision-attempts")]
    [ProducesResponseType<IReadOnlyList<DecisionAttemptDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<DecisionAttemptDto>>> ListDecisionAttempts(
        Guid id,
        [FromServices] GetDecisionAttemptsHandler handler,
        CancellationToken cancellationToken) =>
        Ok(await handler.HandleAsync(new GetDecisionAttemptsQuery(id), cancellationToken));

    /// <summary>Read the audit trail in the order the actions happened.</summary>
    [HttpGet("{id:guid}/audit")]
    [ProducesResponseType<PagedResult<AuditEntryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<AuditEntryDto>>> ListAuditEntries(
        Guid id,
        [FromServices] GetAuditHistoryHandler handler,
        CancellationToken cancellationToken,
        [FromQuery, Range(1, PageRequest.MaxNumber)] int page = 1,
        [FromQuery, Range(1, PageRequest.MaxSize)] int pageSize = PageRequest.MaxSize) =>
        await handler.HandleAsync(new GetAuditHistoryQuery(id, new PageRequest(page, pageSize)), cancellationToken);
}
