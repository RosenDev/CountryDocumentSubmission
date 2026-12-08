using System.ComponentModel.DataAnnotations;

namespace CountrySubmission.Submissions.Contracts.Models;

public sealed record AssignReviewerRequest
{
    /// <summary>A Reviewer of the submission's country, other than the Editor.</summary>
    /// <example>20000000-0000-0000-0000-000000000002</example>
    [Required]
    public Guid? ReviewerId { get; init; }
}
