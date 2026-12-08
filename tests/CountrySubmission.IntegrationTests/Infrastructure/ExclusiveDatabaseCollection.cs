namespace CountrySubmission.IntegrationTests.Infrastructure;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ExclusiveDatabaseCollection
{
    public const string Name = "Exclusive database access";
}
