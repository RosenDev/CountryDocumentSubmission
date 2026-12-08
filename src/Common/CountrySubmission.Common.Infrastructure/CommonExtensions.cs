using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace CountrySubmission.Common.Infrastructure;

/// <summary>Small helpers for framework types.</summary>
public static class CommonExtensions
{
    public static Guid? GetUserId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ? userId : null;

    public static async Task<byte[]> ReadAllBytesAsync(this IFormFile file, CancellationToken cancellationToken)
    {
        var content = new byte[file.Length];
        await using var stream = file.OpenReadStream();
        await stream.ReadExactlyAsync(content, cancellationToken);

        return content;
    }

    /// <summary>
    /// Current UTC time at PostgreSQL's microsecond precision, so the value returned by a command is identical to
    /// the one read back later.
    /// </summary>
    public static DateTimeOffset GetUtcNowInMicroseconds(this TimeProvider timeProvider)
    {
        var now = timeProvider.GetUtcNow();
        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
    }
}
