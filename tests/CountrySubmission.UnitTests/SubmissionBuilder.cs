using CountrySubmission.Domain.Entities;
using CountrySubmission.Domain.Enums;
using CountrySubmission.Domain.ValueObjects;

namespace CountrySubmission.UnitTests;

/// <summary>Shared identities, and submissions brought to a given status through real domain calls.</summary>
internal static class SubmissionBuilder
{
    public static readonly Guid CountryId = Guid.NewGuid();
    public static readonly Guid OtherCountryId = Guid.NewGuid();
    public static readonly Guid Editor = Guid.NewGuid();
    public static readonly Guid Reviewer = Guid.NewGuid();
    public static readonly Guid OtherReviewer = Guid.NewGuid();
    public static readonly DateTimeOffset Now = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

    public static readonly UserCountryRole ReviewerRole = new(Reviewer, CountryId, CountryRole.Reviewer);
    public static readonly UserCountryRole OtherReviewerRole = new(OtherReviewer, CountryId, CountryRole.Reviewer);
    public static readonly Recipient LocalRecipient = new(Guid.NewGuid(), CountryId, "Fictional Archive");

    public static DocumentFile File(string text = "A", string name = "decision.pdf") =>
        DocumentFile.Create(name, TestDocuments.PdfType, TestDocuments.Pdf(text));

    public static Submission Draft() => Submission.Create(CountryId, Editor, Now);

    public static Submission ReadyToSubmit()
    {
        var submission = Draft();
        submission.UploadDocument(Editor, File(), Now);
        submission.AssignReviewer(Editor, Reviewer, ReviewerRole, Now);
        return submission;
    }

    public static Submission InStatus(SubmissionStatus status)
    {
        var submission = ReadyToSubmit();
        if (status == SubmissionStatus.Draft)
        {
            return submission;
        }

        submission.SubmitForReview(Editor, ReviewerRole, Now);
        if (status == SubmissionStatus.PendingReview)
        {
            return submission;
        }

        if (status == SubmissionStatus.ReturnedForRevision)
        {
            submission.ReturnForRevision(Reviewer, submission.CurrentDecisionAttemptId!.Value, "Fix it", Now);
            return submission;
        }

        submission.Approve(Reviewer, submission.CurrentDecisionAttemptId!.Value, Now);
        if (status == SubmissionStatus.Completed)
        {
            submission.CompleteDistribution(Editor, LocalRecipient, Now);
        }

        return submission;
    }
}
