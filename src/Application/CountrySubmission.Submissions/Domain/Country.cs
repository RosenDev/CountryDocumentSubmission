namespace CountrySubmission.Submissions.Domain;

internal sealed class Country(Guid id, string code, string name)
{
    public Guid Id { get; private set; } = id;

    public string Code { get; private set; } = code;

    public string Name { get; private set; } = name;
}
