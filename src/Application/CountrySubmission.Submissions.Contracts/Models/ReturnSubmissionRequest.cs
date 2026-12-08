using System.ComponentModel.DataAnnotations;

namespace CountrySubmission.Submissions.Contracts.Models;

public sealed record ReturnSubmissionRequest
{
    /// <summary>The attempt that was reviewed. Rejected if a newer one exists.</summary>
    [Required]
    public Guid? DecisionAttemptId { get; init; }

    /// <summary>What the Editor needs to change, up to 2000 characters.</summary>
    /// <example>Required information is missing.</example>
    [Required]
    public string? Reason { get; init; }
}
