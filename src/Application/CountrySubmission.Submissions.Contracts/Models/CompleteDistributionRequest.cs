using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace CountrySubmission.Submissions.Contracts.Models;

public sealed record CompleteDistributionRequest
{
    [Description("A recipient in the submission's country.")]
    [Required]
    public Guid? RecipientId { get; init; }
}
