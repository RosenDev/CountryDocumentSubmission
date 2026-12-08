namespace CountrySubmission.Submissions.Contracts.Models;

/// <summary>A document to download. Returned as a file, never as JSON.</summary>
public sealed record DocumentContent(string FileName, string ContentType, byte[] Content);
