using System.ComponentModel.DataAnnotations;

namespace CountrySubmission.Submissions.Contracts.Models;

public sealed record CompleteDistributionRequest
{
    /// <summary>A recipient in the submission's country.</summary>
    /// <example>30000000-0000-0000-0000-000000000001</example>
    [Required]
    public Guid? RecipientId { get; init; }
}
