namespace CountrySubmission.Submissions.Domain;

internal sealed class Recipient(Guid id, Guid countryId, string displayName)
{
    public Guid Id { get; private set; } = id;

    public Guid CountryId { get; private set; } = countryId;

    public string DisplayName { get; private set; } = displayName;
}
