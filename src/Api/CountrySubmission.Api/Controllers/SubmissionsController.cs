using System.ComponentModel.DataAnnotations;
using CountrySubmission.Submissions.Contracts;
using CountrySubmission.Submissions.Contracts.Commands;
using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Contracts.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CountrySubmission.Api.Controllers;

[ApiController]
[Route("submissions")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class SubmissionsController(IMediator mediator) : ControllerBase
{
    /// <summary>Create a submission in Draft. Editors only.</summary>
    [HttpPost]
    [ProducesResponseType<SubmissionDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<SubmissionDto>> Create(
        CreateSubmissionRequest request,
        CancellationToken cancellationToken)
    {
        var submission = await mediator.Send(request.ToCommand(), cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = submission.Id }, submission);
    }

    /// <summary>List the submissions you own as Editor or are assigned to as Reviewer, newest first.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<SubmissionDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<SubmissionDto>>> List(
        [FromQuery] Guid? countryId = null,
        [FromQuery] SubmissionStatus? status = null,
        [FromQuery, Range(1, PageRequest.MaxNumber)] int page = 1,
        [FromQuery, Range(1, PageRequest.MaxSize)] int pageSize = PageRequest.DefaultSize,
        CancellationToken cancellationToken = default) =>
        await mediator.Send(
            new GetSubmissionsQuery(countryId, status, new PageRequest(page, pageSize)),
            cancellationToken);

    /// <summary>Get one submission, including the actions available to you right now.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<SubmissionDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SubmissionDetailsDto>> Get(
        Guid id,
        CancellationToken cancellationToken) =>
        await mediator.Send(new GetSubmissionQuery(id), cancellationToken);

    /// <summary>Assign or change the Reviewer. Draft and ReturnedForRevision only.</summary>
    [HttpPut("{id:guid}/reviewer")]
    [ProducesResponseType<SubmissionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SubmissionDto>> AssignReviewer(
        Guid id,
        AssignReviewerRequest request,
        CancellationToken cancellationToken) =>
        await mediator.Send(request.ToCommand(id), cancellationToken);

    /// <summary>Submit, or resubmit after a return. Freezes the draft into a new immutable snapshot.</summary>
    [HttpPost("{id:guid}/submit")]
    [ProducesResponseType<SubmissionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SubmissionDto>> Submit(
        Guid id,
        CancellationToken cancellationToken) =>
        await mediator.Send(new SubmitForReviewCommand(id), cancellationToken);

    /// <summary>Approve the current decision attempt. Assigned Reviewer only.</summary>
    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType<SubmissionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SubmissionDto>> Approve(
        Guid id,
        ApproveSubmissionRequest request,
        CancellationToken cancellationToken) =>
        await mediator.Send(request.ToCommand(id), cancellationToken);

    /// <summary>Return the current decision attempt for revision, with a reason. Assigned Reviewer only.</summary>
    [HttpPost("{id:guid}/return")]
    [ProducesResponseType<SubmissionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SubmissionDto>> Return(
        Guid id,
        ReturnSubmissionRequest request,
        CancellationToken cancellationToken) =>
        await mediator.Send(request.ToCommand(id), cancellationToken);

    /// <summary>Select the recipient and complete the distribution step. Approved submissions only.</summary>
    [HttpPost("{id:guid}/distribution")]
    [ProducesResponseType<SubmissionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SubmissionDto>> CompleteDistribution(
        Guid id,
        CompleteDistributionRequest request,
        CancellationToken cancellationToken) =>
        await mediator.Send(request.ToCommand(id), cancellationToken);

    /// <summary>List every review round with its snapshot, Reviewer and outcome, oldest first.</summary>
    [HttpGet("{id:guid}/decision-attempts")]
    [ProducesResponseType<IReadOnlyList<DecisionAttemptDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<DecisionAttemptDto>>> ListDecisionAttempts(
        Guid id,
        CancellationToken cancellationToken) =>
        Ok(await mediator.Send(new GetDecisionAttemptsQuery(id), cancellationToken));

    /// <summary>Read the audit trail in the order the actions happened.</summary>
    [HttpGet("{id:guid}/audit")]
    [ProducesResponseType<PagedResult<AuditEntryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<AuditEntryDto>>> ListAuditEntries(
        Guid id,
        [FromQuery, Range(1, PageRequest.MaxNumber)] int page = 1,
        [FromQuery, Range(1, PageRequest.MaxSize)] int pageSize = PageRequest.MaxSize,
        CancellationToken cancellationToken = default) =>
        await mediator.Send(new GetAuditHistoryQuery(id, new PageRequest(page, pageSize)), cancellationToken);
}
