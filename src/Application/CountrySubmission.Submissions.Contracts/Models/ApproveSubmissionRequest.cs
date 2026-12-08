using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace CountrySubmission.Submissions.Contracts.Models;

public sealed record ApproveSubmissionRequest
{
    [Description("The attempt that was reviewed. Rejected if a newer one exists.")]
    [Required]
    public Guid? DecisionAttemptId { get; init; }
}
