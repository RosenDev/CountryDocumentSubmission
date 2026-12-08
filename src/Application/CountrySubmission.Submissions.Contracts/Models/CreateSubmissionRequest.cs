using System.ComponentModel.DataAnnotations;

namespace CountrySubmission.Submissions.Contracts.Models;

public sealed record CreateSubmissionRequest
{
    /// <summary>Country the document belongs to. The caller must be an Editor there.</summary>
    /// <example>10000000-0000-0000-0000-000000000001</example>
    [Required]
    public Guid? CountryId { get; init; }
}
