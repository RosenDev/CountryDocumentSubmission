using System.ComponentModel.DataAnnotations;

namespace CountrySubmission.Api.Controllers;

// Identifiers are nullable so that a missing value is reported as missing instead of silently becoming an empty GUID.

public sealed record CreateSubmissionRequest
{
    /// <summary>Country the document belongs to. The caller must be an Editor there.</summary>
    /// <example>10000000-0000-0000-0000-000000000001</example>
    [Required]
    public Guid? CountryId { get; init; }
}

public sealed record AssignReviewerRequest
{
    /// <summary>A Reviewer of the submission's country, other than the Editor.</summary>
    /// <example>20000000-0000-0000-0000-000000000002</example>
    [Required]
    public Guid? ReviewerId { get; init; }
}

public sealed record ApproveRequest
{
    /// <summary>The attempt that was reviewed. Rejected if a newer one exists.</summary>
    [Required]
    public Guid? DecisionAttemptId { get; init; }
}

public sealed record ReturnRequest
{
    /// <summary>The attempt that was reviewed. Rejected if a newer one exists.</summary>
    [Required]
    public Guid? DecisionAttemptId { get; init; }

    /// <summary>What the Editor needs to change, up to 2000 characters.</summary>
    /// <example>Required information is missing.</example>
    [Required]
    public string? Reason { get; init; }
}

public sealed record CompleteDistributionRequest
{
    /// <summary>A recipient in the submission's country.</summary>
    /// <example>30000000-0000-0000-0000-000000000001</example>
    [Required]
    public Guid? RecipientId { get; init; }
}
