using System.ComponentModel.DataAnnotations;

namespace CountrySubmission.Submissions.Contracts.Models;

public sealed record ApproveSubmissionRequest
{
    /// <summary>The attempt that was reviewed. Rejected if a newer one exists.</summary>
    [Required]
    public Guid? DecisionAttemptId { get; init; }
}
