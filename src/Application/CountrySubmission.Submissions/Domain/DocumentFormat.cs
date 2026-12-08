using System.IO.Compression;

namespace CountrySubmission.Submissions.Domain;

/// <summary>A supported file format and the checks that prove a file really has that format.</summary>
internal sealed class DocumentFormat
{
    private const int MaxDocxEntries = 5_000;

    public static readonly DocumentFormat Pdf = new(".pdf", "application/pdf", LooksLikePdf);

    public static readonly DocumentFormat Docx = new(
        ".docx",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        LooksLikeDocx);

    private static readonly DocumentFormat[] Supported = [Pdf, Docx];

    private readonly Func<byte[], bool> _matches;

    private DocumentFormat(string extension, string contentType, Func<byte[], bool> matches)
    {
        Extension = extension;
        ContentType = contentType;
        _matches = matches;
    }

    public string Extension { get; }

    public string ContentType { get; }

    public static DocumentFormat? FromFileName(string fileName)
    {
        var extension = Path.GetExtension(fileName);
        return Array.Find(Supported, f => f.Extension.Equals(extension, StringComparison.OrdinalIgnoreCase));
    }

    public bool Matches(byte[] content) => _matches(content);

    private static bool LooksLikePdf(byte[] content) => content.AsSpan().StartsWith("%PDF-"u8);

    /// <summary>
    /// A DOCX is a ZIP package with known parts. Only the central countries is read and no entry is ever
    /// decompressed, so a "zip bomb" cannot expand here.
    /// </summary>
    private static bool LooksLikeDocx(byte[] content)
    {
        if (!content.AsSpan().StartsWith("PK\u0003\u0004"u8))
        {
            return false;
        }

        try
        {
            using var archive = new ZipArchive(new MemoryStream(content, writable: false), ZipArchiveMode.Read);

            return archive.Entries.Count <= MaxDocxEntries
                && archive.GetEntry("[Content_Types].xml") is not null
                && archive.GetEntry("word/document.xml") is not null
                // Macro-enabled documents renamed to .docx are not plain documents.
                && archive.GetEntry("word/vbaProject.bin") is null;
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException or ArgumentException)
        {
            return false;
        }
    }
}
