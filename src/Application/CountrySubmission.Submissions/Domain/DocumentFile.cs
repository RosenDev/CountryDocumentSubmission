using System.Globalization;
using System.Text;
using CountrySubmission.Common.Infrastructure.Exceptions;
using CountrySubmission.Submissions.Contracts.Commands;
using CountrySubmission.Submissions.Domain.Exceptions;

namespace CountrySubmission.Submissions.Domain;

/// <summary>
/// An uploaded file that has passed every document rule. <see cref="Create"/> is the only way to obtain one,
/// so code that receives a <see cref="DocumentFile"/> never has to validate it again.
/// </summary>
internal sealed class DocumentFile
{
    public const int MaxSizeInBytes = UploadDocumentCommand.MaxFileSizeInBytes;
    public const int MaxFileNameLength = 255;

    private const string GenericBinaryContentType = "application/octet-stream";

    private readonly byte[] _content;

    private DocumentFile(string fileName, string contentType, byte[] content)
    {
        FileName = fileName;
        ContentType = contentType;
        _content = content;
    }

    public string FileName { get; }

    /// <summary>Derived from the verified format, never copied from the client.</summary>
    public string ContentType { get; }

    public int Size => _content.Length;

    public byte[] GetContent() => _content.ToArray();

    public static DocumentFile Create(string? fileName, string? declaredContentType, byte[] content)
    {
        ArgumentNullException.ThrowIfNull(content);

        var safeName = SanitizeFileName(fileName);

        if (content.Length == 0)
        {
            throw new InvalidInputException(SubmissionErrorCodes.DocumentEmpty, "The document is empty.");
        }

        if (content.Length > MaxSizeInBytes)
        {
            throw new PayloadTooLargeException(MaxSizeInBytes);
        }

        var format = DocumentFormat.FromFileName(safeName)
            ?? throw new UnsupportedContentException("Only PDF and DOCX documents are supported.");

        if (!IsAcceptableContentType(declaredContentType, format))
        {
            throw new UnsupportedContentException(
                $"The declared content type does not match a '{format.Extension}' document.");
        }

        if (!format.Matches(content))
        {
            throw new UnsupportedContentException(
                $"The file content is not a valid '{format.Extension}' document.");
        }

        return new DocumentFile(safeName, format.ContentType, content.ToArray());
    }

    /// <summary>
    /// Many HTTP clients send no type, or a generic one, for DOCX. That is accepted because the content itself is
    /// verified; a specific but contradicting type is not.
    /// </summary>
    private static bool IsAcceptableContentType(string? declared, DocumentFormat format)
    {
        var mediaType = declared?.Split(';')[0].Trim();

        return string.IsNullOrEmpty(mediaType)
            || mediaType.Equals(GenericBinaryContentType, StringComparison.OrdinalIgnoreCase)
            || mediaType.Equals(format.ContentType, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Drops any client path and invisible characters (control codes, right-to-left overrides).</summary>
    private static string SanitizeFileName(string? fileName)
    {
        // Both separators are handled explicitly: Path.GetFileName ignores '\' on Linux.
        var name = fileName?.Split('/', '\\')[^1] ?? string.Empty;

        var builder = new StringBuilder(name.Length);
        foreach (var rune in name.EnumerateRunes())
        {
            if (Rune.GetUnicodeCategory(rune) is not (UnicodeCategory.Control or UnicodeCategory.Format
                or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator))
            {
                builder.Append(rune.ToString());
            }
        }

        var safeName = builder.ToString().Trim();

        var hasName = !string.IsNullOrWhiteSpace(Path.GetFileNameWithoutExtension(safeName));
        if (!hasName || safeName.Length > MaxFileNameLength)
        {
            throw new InvalidInputException(
                SubmissionErrorCodes.FileNameInvalid,
                $"A file name of at most {MaxFileNameLength} characters is required.");
        }

        return safeName;
    }
}
