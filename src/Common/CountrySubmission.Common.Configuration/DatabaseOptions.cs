using System.ComponentModel.DataAnnotations;

namespace CountrySubmission.Common.Configuration;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    [Required]
    public string ConnectionString { get; init; } = string.Empty;

    /// <summary>Off by default: in production, migrations are a deployment step.</summary>
    public bool ApplyMigrationsOnStartup { get; init; }

    /// <summary>Off by default: fictional users must never reach a real environment.</summary>
    public bool SeedDemoData { get; init; }
}
