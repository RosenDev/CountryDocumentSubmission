namespace CountrySubmission.Submissions.Domain;

internal sealed class UserCountryRole(Guid userId, Guid countryId, CountryRole role)
{
    public Guid UserId { get; private set; } = userId;

    public Guid CountryId { get; private set; } = countryId;

    public CountryRole Role { get; private set; } = role;
}
