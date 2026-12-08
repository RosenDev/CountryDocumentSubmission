using System.ComponentModel;

namespace CountrySubmission.Submissions.Contracts.Models;

public sealed record SubmissionDetailsDto : SubmissionDto
{
    [Description("Metadata of the working document. Visible to the Editors of the country.")]
    public required DraftDocumentDto? DraftDocument { get; init; }

    [Description("The completed distribution step, if any.")]
    public required DistributionDto? Distribution { get; init; }

    [Description("What the current user can do now, given their relation to the submission and its status.")]
    public required IReadOnlyList<WorkflowAction> AvailableActions { get; init; }
}
