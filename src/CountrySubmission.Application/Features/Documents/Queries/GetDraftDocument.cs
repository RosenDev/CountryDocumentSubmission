using CountrySubmission.Application.Abstractions;
using CountrySubmission.Application.Common;

namespace CountrySubmission.Application.Features.Documents.Queries;

public sealed record GetDraftDocumentQuery(Guid SubmissionId);

public sealed record DocumentContent(string FileName, string ContentType, byte[] Content);

public sealed class GetDraftDocumentHandler(SubmissionAccess access, ISubmissionReadStore readStore)
{
    public async Task<DocumentContent> HandleAsync(GetDraftDocumentQuery query, CancellationToken cancellationToken)
    {
        await access.AuthorizeReadAsync(query.SubmissionId, SubmissionOperation.ReadDraftDocument, cancellationToken);

        return await readStore.FindDraftContentAsync(query.SubmissionId, cancellationToken)
            ?? throw new ResourceNotFoundException("Draft document");
    }
}
