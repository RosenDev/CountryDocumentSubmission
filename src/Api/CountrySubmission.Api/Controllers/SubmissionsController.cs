using System.ComponentModel.DataAnnotations;
using CountrySubmission.Submissions.Contracts;
using CountrySubmission.Submissions.Contracts.Commands;
using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Contracts.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CountrySubmission.Api.Controllers;

[ApiController]
[Authorize]
[Route("submissions")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class SubmissionsController(IMediator mediator) : ControllerBase
{
    [HttpPost]
    [EndpointSummary("Create a submission in Draft. Editors only.")]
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

    [HttpGet]
    [EndpointSummary("List the submissions of the countries where you are an Editor and those assigned to you as Reviewer, newest first.")]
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

    [HttpGet("{id:guid}")]
    [EndpointSummary("Get one submission, including the actions available to you right now.")]
    [ProducesResponseType<SubmissionDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SubmissionDetailsDto>> Get(
        Guid id,
        CancellationToken cancellationToken) =>
        await mediator.Send(new GetSubmissionQuery(id), cancellationToken);

    [HttpPut("{id:guid}/reviewer")]
    [EndpointSummary("Assign or change the Reviewer. Draft and ReturnedForRevision only.")]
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

    [HttpPost("{id:guid}/submit")]
    [EndpointSummary("Submit, or resubmit after a return. Freezes the draft into a new immutable snapshot.")]
    [ProducesResponseType<SubmissionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SubmissionDto>> Submit(
        Guid id,
        CancellationToken cancellationToken) =>
        await mediator.Send(new SubmitForReviewCommand(id), cancellationToken);

    [HttpPost("{id:guid}/approve")]
    [EndpointSummary("Approve the current decision attempt. Assigned Reviewer only.")]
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

    [HttpPost("{id:guid}/return")]
    [EndpointSummary("Return the current decision attempt for revision, with a reason. Assigned Reviewer only.")]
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

    [HttpPost("{id:guid}/withdraw")]
    [EndpointSummary("Withdraw a submission from review, for example when the Reviewer is unavailable. Editors only.")]
    [ProducesResponseType<SubmissionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SubmissionDto>> Withdraw(
        Guid id,
        CancellationToken cancellationToken) =>
        await mediator.Send(new WithdrawSubmissionCommand(id), cancellationToken);

    [HttpPost("{id:guid}/distribution")]
    [EndpointSummary("Select the recipient and complete the distribution step. Approved submissions only.")]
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

    [HttpGet("{id:guid}/decision-attempts")]
    [EndpointSummary("List every review round with its snapshot, Reviewer and outcome, oldest first.")]
    [ProducesResponseType<IReadOnlyList<DecisionAttemptDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<DecisionAttemptDto>>> ListDecisionAttempts(
        Guid id,
        CancellationToken cancellationToken) =>
        Ok(await mediator.Send(new GetDecisionAttemptsQuery(id), cancellationToken));

    [HttpGet("{id:guid}/audit")]
    [EndpointSummary("Read the audit trail in the order the actions happened.")]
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
