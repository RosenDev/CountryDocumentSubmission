using CountrySubmission.Submissions.Contracts.Models;
using MediatR;

namespace CountrySubmission.Submissions.Contracts.Commands;

public sealed record UploadDocumentCommand(Guid SubmissionId, string? FileName, string? ContentType, byte[] Content)
    : IRequest<SubmissionDto>
{
    public const int MaxFileSizeInBytes = 10 * 1024 * 1024;
}
