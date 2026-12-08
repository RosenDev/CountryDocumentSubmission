namespace CountrySubmission.Submissions.Contracts.Models;

/// <summary>A submission with its step details and what the current user can do next.</summary>
public sealed record SubmissionDetailsDto : SubmissionDto
{
    /// <summary>Metadata of the working document. Visible to the owning Editor only.</summary>
    public required DraftDocumentDto? DraftDocument { get; init; }

    /// <summary>The completed distribution step, if any.</summary>
    public required DistributionDto? Distribution { get; init; }

    /// <summary>What the current user can do now, given their relation to the submission and its status.</summary>
    public required IReadOnlyList<WorkflowAction> AvailableActions { get; init; }
}
