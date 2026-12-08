using System.IO.Compression;
using System.Text;

namespace CountrySubmission.TestSupport;

internal static class TestDocuments
{
    public const string PdfType = "application/pdf";
    public const string DocxType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    public static byte[] Pdf(string text = "Fictional decision") =>
        Encoding.UTF8.GetBytes($"%PDF-1.4\n% {text}\n%%EOF\n");

    public static byte[] PdfOfSize(int size)
    {
        var content = new byte[size];
        "%PDF-1.4\n"u8.CopyTo(content);
        return content;
    }

    public static byte[] Docx() => Zip("[Content_Types].xml", "word/document.xml");

    public static byte[] Zip(params string[] entryNames)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var name in entryNames)
            {
                var entry = archive.CreateEntry(name);
                entry.LastWriteTime = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

                using var writer = new StreamWriter(entry.Open());
                writer.Write("<fictional/>");
            }
        }

        return stream.ToArray();
    }
}
