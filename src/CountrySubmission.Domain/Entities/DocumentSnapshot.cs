using System.Security.Cryptography;

namespace CountrySubmission.Domain.Entities;

/// <summary>
/// The exact document sent for review in one decision attempt. It has no mutating members, and it owns a private
/// copy of the bytes, so later changes to the draft cannot reach it.
/// </summary>
public sealed class DocumentSnapshot : IAppendOnly
{
    private byte[] _content = [];

    private DocumentSnapshot()
    {
    }

    internal DocumentSnapshot(DraftDocument draft, int version, Guid createdBy, DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        SubmissionId = draft.SubmissionId;
        Version = version;
        FileName = draft.FileName;
        ContentType = draft.ContentType;
        _content = draft.GetContent();
        FileSize = _content.Length;
        ContentHash = ComputeHash(_content);
        CreatedBy = createdBy;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid SubmissionId { get; private set; }

    public int Version { get; private set; }

    public string FileName { get; private set; } = string.Empty;

    public string ContentType { get; private set; } = string.Empty;

    public int FileSize { get; private set; }

    /// <summary>Lower-case hexadecimal SHA-256. Detects corruption; it does not by itself prevent modification.</summary>
    public string ContentHash { get; private set; } = string.Empty;

    public Guid CreatedBy { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public byte[] GetContent() => _content.ToArray();

    public static string ComputeHash(byte[] content) => Convert.ToHexStringLower(SHA256.HashData(content));
}
