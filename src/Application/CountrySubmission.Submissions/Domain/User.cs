namespace CountrySubmission.Submissions.Domain;

internal sealed class User(Guid id, string displayName)
{
    public Guid Id { get; private set; } = id;

    public string DisplayName { get; private set; } = displayName;
}
