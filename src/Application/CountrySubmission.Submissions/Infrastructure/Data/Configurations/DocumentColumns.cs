using CountrySubmission.Submissions.Domain;

namespace CountrySubmission.Submissions.Infrastructure.Data.Configurations;

internal static class DocumentColumns
{
    /// <summary>Private field that holds the bytes, so the entities never expose a mutable array.</summary>
    public const string ContentField = "_content";

    public const int MaxContentTypeLength = 100;

    public static readonly string ContentCheck =
        $"""octet_length("Content") = "FileSize" AND "FileSize" BETWEEN 1 AND {DocumentFile.MaxSizeInBytes}""";
}
