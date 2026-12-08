using CountrySubmission.Domain.ValueObjects;

namespace CountrySubmission.Domain.Entities;

/// <summary>The Editor's working copy. Mutable by design; history lives in <see cref="DocumentSnapshot"/>.</summary>
public sealed class DraftDocument
{
    private byte[] _content = [];

    private DraftDocument()
    {
    }

    internal DraftDocument(Guid submissionId, DocumentFile file, Guid updatedBy, DateTimeOffset updatedAt)
    {
        Id = Guid.CreateVersion7();
        SubmissionId = submissionId;
        Replace(file, updatedBy, updatedAt);
    }

    public Guid Id { get; private set; }

    public Guid SubmissionId { get; private set; }

    public string FileName { get; private set; } = string.Empty;

    public string ContentType { get; private set; } = string.Empty;

    public int FileSize { get; private set; }

    public Guid UpdatedBy { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public byte[] GetContent() => _content.ToArray();

    internal void Replace(DocumentFile file, Guid updatedBy, DateTimeOffset updatedAt)
    {
        FileName = file.FileName;
        ContentType = file.ContentType;
        FileSize = file.Size;
        _content = file.GetContent();
        UpdatedBy = updatedBy;
        UpdatedAt = updatedAt;
    }
}
