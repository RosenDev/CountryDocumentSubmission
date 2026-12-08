using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Contracts.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CountrySubmission.Api.Controllers;

[ApiController]
[Route("countries/{id:guid}")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public sealed class CountriesController(IMediator mediator) : ControllerBase
{
    /// <summary>List the Reviewers you can assign in this country. Editors only.</summary>
    [HttpGet("reviewers")]
    [ProducesResponseType<IReadOnlyList<ReviewerDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ReviewerDto>>> ListReviewers(
        Guid id,
        CancellationToken cancellationToken) =>
        Ok(await mediator.Send(new GetEligibleReviewersQuery(id), cancellationToken));

    /// <summary>List the recipients available in this country. Editors only.</summary>
    [HttpGet("recipients")]
    [ProducesResponseType<IReadOnlyList<RecipientDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RecipientDto>>> ListRecipients(
        Guid id,
        CancellationToken cancellationToken) =>
        Ok(await mediator.Send(new GetRecipientsQuery(id), cancellationToken));
}
