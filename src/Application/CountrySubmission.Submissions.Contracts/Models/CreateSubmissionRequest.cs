using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace CountrySubmission.Submissions.Contracts.Models;

public sealed record CreateSubmissionRequest
{
    [Description("Country the document belongs to. The caller must be an Editor there.")]
    [Required]
    public Guid? CountryId { get; init; }
}
