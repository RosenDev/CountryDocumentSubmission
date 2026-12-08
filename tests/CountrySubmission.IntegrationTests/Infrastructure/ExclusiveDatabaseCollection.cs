namespace CountrySubmission.IntegrationTests.Infrastructure;

/// <summary>For tests that run DDL or TRUNCATE. Their table locks would deadlock with tests running in parallel.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ExclusiveDatabaseCollection
{
    public const string Name = "Exclusive database access";
}
