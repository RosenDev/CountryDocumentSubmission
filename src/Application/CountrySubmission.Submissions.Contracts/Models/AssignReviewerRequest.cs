using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace CountrySubmission.Submissions.Contracts.Models;

public sealed record AssignReviewerRequest
{
    [Description("A Reviewer of the submission's country, other than the Editor.")]
    [Required]
    public Guid? ReviewerId { get; init; }
}
