namespace CountrySubmission.Domain.Entities;

/// <summary>Someone a document can be distributed to. Not necessarily a user of this application.</summary>
public sealed class Recipient(Guid id, Guid countryId, string displayName)
{
    public Guid Id { get; private set; } = id;

    public Guid CountryId { get; private set; } = countryId;

    public string DisplayName { get; private set; } = displayName;
}
