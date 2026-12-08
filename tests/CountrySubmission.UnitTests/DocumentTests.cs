using System.Text;
using CountrySubmission.Common.Infrastructure.Exceptions;
using CountrySubmission.Submissions.Domain;
using CountrySubmission.Submissions.Domain.Exceptions;
using static CountrySubmission.UnitTests.SubmissionBuilder;

namespace CountrySubmission.UnitTests;

public sealed class DocumentTests
{
    [Fact]
    public void Snapshot_content_cannot_be_changed_through_any_exposed_array()
    {
        var uploaded = TestDocuments.Pdf("original");
        var submission = Draft();
        submission.UploadDocument(Editor, DocumentFile.Create("a.pdf", TestDocuments.PdfType, uploaded), Now);
        submission.AssignReviewer(Editor, Reviewer, ReviewerRole, Now);
        submission.SubmitForReview(Editor, ReviewerRole, Now);
        var snapshot = submission.Snapshots.Single();

        Array.Clear(uploaded);
        Array.Clear(submission.DraftDocument!.GetContent());
        Array.Clear(snapshot.GetContent());

        Assert.Equal(TestDocuments.Pdf("original"), snapshot.GetContent());
        Assert.Equal(DocumentSnapshot.ComputeHash(TestDocuments.Pdf("original")), snapshot.ContentHash);
    }

    [Fact]
    public void Content_hash_is_standard_sha256() =>
        Assert.Equal(
            "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad",
            DocumentSnapshot.ComputeHash("abc"u8.ToArray()));

    [Fact]
    public void Snapshot_exposes_no_way_to_modify_it()
    {
        Assert.DoesNotContain(typeof(DocumentSnapshot).GetProperties(), p => p.SetMethod?.IsPublic == true);
        Assert.Empty(typeof(DocumentSnapshot).GetConstructors());
    }

    [Theory]
    [InlineData("a.pdf", "application/pdf")]
    [InlineData("A.PDF", "Application/PDF")]
    [InlineData("a.pdf", "application/pdf; charset=binary")]
    [InlineData("a.pdf", "application/octet-stream")]
    [InlineData("a.pdf", "")]
    [InlineData("a.pdf", null)]
    public void Pdf_is_accepted_and_gets_the_verified_type(string name, string? declaredType)
    {
        var file = DocumentFile.Create(name, declaredType, TestDocuments.Pdf());

        Assert.Equal(TestDocuments.PdfType, file.ContentType);
    }

    [Fact]
    public void Docx_is_accepted()
    {
        var file = DocumentFile.Create("a.docx", TestDocuments.DocxType, TestDocuments.Docx());

        Assert.Equal(TestDocuments.DocxType, file.ContentType);
    }

    public static TheoryData<string, string, string, byte[]> UnsupportedFiles() => new()
    {
        { "other extension", "a.txt", "text/plain", "hello"u8.ToArray() },
        { "no extension", "a", TestDocuments.PdfType, TestDocuments.Pdf() },
        { "double extension", "a.pdf.exe", TestDocuments.PdfType, TestDocuments.Pdf() },
        { "contradicting type", "a.pdf", "text/html", TestDocuments.Pdf() },
        { "text named pdf", "a.pdf", TestDocuments.PdfType, "<html></html>"u8.ToArray() },
        { "docx named pdf", "a.pdf", TestDocuments.PdfType, TestDocuments.Docx() },
        { "pdf named docx", "a.docx", TestDocuments.DocxType, TestDocuments.Pdf() },
        { "plain zip", "a.docx", TestDocuments.DocxType, TestDocuments.Zip("readme.txt") },
        { "spreadsheet", "a.docx", TestDocuments.DocxType, TestDocuments.Zip("[Content_Types].xml", "xl/workbook.xml") },
        {
            "macro-enabled", "a.docx", TestDocuments.DocxType,
            TestDocuments.Zip("[Content_Types].xml", "word/document.xml", "word/vbaProject.bin")
        },
        { "truncated zip", "a.docx", TestDocuments.DocxType, TestDocuments.Docx()[..40] },
        { "only the zip signature", "a.docx", TestDocuments.DocxType, "PK\u0003\u0004"u8.ToArray() }
    };

    [Theory]
    [MemberData(nameof(UnsupportedFiles))]
    public void Anything_else_is_rejected(string reason, string name, string type, byte[] content)
    {
        var exception = Record.Exception(() => DocumentFile.Create(name, type, content));

        Assert.True(exception is UnsupportedContentException, $"Expected rejection of: {reason}");
    }

    [Fact]
    public void Docx_with_an_absurd_number_of_entries_is_rejected()
    {
        string[] names = ["[Content_Types].xml", "word/document.xml", .. Enumerable.Range(0, 5_000).Select(i => $"x/{i}")];

        Assert.Throws<UnsupportedContentException>(() =>
            DocumentFile.Create("a.docx", TestDocuments.DocxType, TestDocuments.Zip(names)));
    }

    [Fact]
    public void Size_limit_is_exactly_10_megabytes()
    {
        const int limit = 10 * 1024 * 1024;

        Assert.Equal(limit, DocumentFile.Create("a.pdf", null, TestDocuments.PdfOfSize(limit)).Size);
        Assert.Throws<PayloadTooLargeException>(() =>
            DocumentFile.Create("a.pdf", null, TestDocuments.PdfOfSize(limit + 1)));
    }

    [Fact]
    public void Empty_file_is_rejected()
    {
        var exception = Assert.Throws<InvalidInputException>(() => DocumentFile.Create("a.pdf", null, []));

        Assert.Equal(SubmissionErrorCodes.DocumentEmpty, exception.Code);
    }

    [Theory]
    [InlineData("../../etc/report.pdf", "report.pdf")]
    [InlineData(@"C:\Users\someone\report.pdf", "report.pdf")]
    [InlineData("re\r\nport\0.pdf", "report.pdf")]
    [InlineData("report\u202Efdp.pdf", "reportfdp.pdf")]
    [InlineData("  решение 2026.pdf ", "решение 2026.pdf")]
    public void File_name_is_reduced_to_a_safe_name(string uploaded, string expected) =>
        Assert.Equal(expected, DocumentFile.Create(uploaded, null, TestDocuments.Pdf()).FileName);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(".pdf")]
    [InlineData("folder/")]
    public void Missing_file_name_is_rejected(string? name)
    {
        var exception = Assert.Throws<InvalidInputException>(() => DocumentFile.Create(name, null, TestDocuments.Pdf()));

        Assert.Equal(SubmissionErrorCodes.FileNameInvalid, exception.Code);
    }

    [Fact]
    public void File_name_is_limited_to_255_characters()
    {
        var longest = new StringBuilder().Append('a', 251).Append(".pdf").ToString();

        Assert.Equal(longest, DocumentFile.Create(longest, null, TestDocuments.Pdf()).FileName);
        Assert.Throws<InvalidInputException>(() => DocumentFile.Create("a" + longest, null, TestDocuments.Pdf()));
    }
}
