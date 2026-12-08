namespace CountrySubmission.Submissions.Contracts.Models;

public sealed record DocumentContent(string FileName, string ContentType, byte[] Content);
