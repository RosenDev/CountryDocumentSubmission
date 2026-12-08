using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CountrySubmission.Submissions.Infrastructure.Data.Configurations;

internal static class CheckConstraintExtensions
{
    /// <summary>Restricts a text column to the names of an enum.</summary>
    public static void HasEnumCheck<TEntity, TEnum>(this TableBuilder<TEntity> table, string column)
        where TEntity : class
        where TEnum : struct, Enum
    {
        var names = string.Join(", ", Enum.GetNames<TEnum>().Select(name => $"'{name}'"));
        table.HasCheckConstraint($"CK_{table.Name}_{column}", $"\"{column}\" IN ({names})");
    }
}
