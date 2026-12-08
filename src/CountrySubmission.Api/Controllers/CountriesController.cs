using CountrySubmission.Application.Features.Distribution;
using CountrySubmission.Application.Features.Reviewers;
using Microsoft.AspNetCore.Mvc;

namespace CountrySubmission.Api.Controllers;

[ApiController]
[Route("countries/{id:guid}")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public sealed class CountriesController : ControllerBase
{
    /// <summary>List the Reviewers you can assign in this country. Editors only.</summary>
    [HttpGet("reviewers")]
    [ProducesResponseType<IReadOnlyList<ReviewerDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ReviewerDto>>> ListReviewers(
        Guid id,
        [FromServices] GetEligibleReviewersHandler handler,
        CancellationToken cancellationToken) =>
        Ok(await handler.HandleAsync(new GetEligibleReviewersQuery(id), cancellationToken));

    /// <summary>List the recipients available in this country. Editors only.</summary>
    [HttpGet("recipients")]
    [ProducesResponseType<IReadOnlyList<RecipientDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RecipientDto>>> ListRecipients(
        Guid id,
        [FromServices] GetRecipientsHandler handler,
        CancellationToken cancellationToken) =>
        Ok(await handler.HandleAsync(new GetRecipientsQuery(id), cancellationToken));
}
