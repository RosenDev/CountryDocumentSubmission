using System.ComponentModel.DataAnnotations;

namespace CountrySubmission.Common.Configuration;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    [Required]
    public string ConnectionString { get; init; } = string.Empty;

    public bool ApplyMigrationsOnStartup { get; init; }

    public bool SeedDemoData { get; init; }
}
