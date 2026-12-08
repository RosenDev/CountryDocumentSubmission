using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace CountrySubmission.Submissions.Contracts.Models;

public sealed record ReturnSubmissionRequest
{
    [Description("The attempt that was reviewed. Rejected if a newer one exists.")]
    [Required]
    public Guid? DecisionAttemptId { get; init; }

    [Description("What the Editor needs to change, up to 2000 characters.")]
    [Required]
    public string? Reason { get; init; }
}
