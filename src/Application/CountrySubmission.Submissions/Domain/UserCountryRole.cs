namespace CountrySubmission.Submissions.Domain;

/// <summary>Grants a user one role in one country. A user may hold several of these.</summary>
internal sealed class UserCountryRole(Guid userId, Guid countryId, CountryRole role)
{
    public Guid UserId { get; private set; } = userId;

    public Guid CountryId { get; private set; } = countryId;

    public CountryRole Role { get; private set; } = role;
}
