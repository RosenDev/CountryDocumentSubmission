using CountrySubmission.Submissions.Contracts.Models;
using MediatR;

namespace CountrySubmission.Submissions.Contracts.Commands;

/// <summary>Covers both the first submission and every resubmission.</summary>
public sealed record SubmitForReviewCommand(Guid SubmissionId) : IRequest<SubmissionDto>;
