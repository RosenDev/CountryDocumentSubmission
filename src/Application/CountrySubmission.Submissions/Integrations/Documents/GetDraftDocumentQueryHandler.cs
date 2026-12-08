using CountrySubmission.Common.Infrastructure.Exceptions;
using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Contracts.Queries;
using CountrySubmission.Submissions.Infrastructure.Repositories;
using CountrySubmission.Submissions.Services.Authorization;
using MediatR;

namespace CountrySubmission.Submissions.Integrations.Documents;

internal sealed class GetDraftDocumentQueryHandler(SubmissionAccess access, ISubmissionReadRepository submissions)
    : IRequestHandler<GetDraftDocumentQuery, DocumentContent>
{
    public async Task<DocumentContent> Handle(GetDraftDocumentQuery query, CancellationToken cancellationToken)
    {
        await access.EnsureCanReadAsync(query.SubmissionId, SubmissionOperation.ReadDraftDocument, cancellationToken);

        return await submissions.FindDraftContentAsync(query.SubmissionId, cancellationToken)
            ?? throw new ResourceNotFoundException("Draft document");
    }
}
