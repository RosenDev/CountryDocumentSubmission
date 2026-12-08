using Microsoft.EntityFrameworkCore.Diagnostics;

namespace CountrySubmission.IntegrationTests.Infrastructure;

/// <summary>
/// Holds requests just before they write until all competitors have arrived. By then each has read the same version
/// and passed every check, so the collision happens on every run instead of by luck.
/// </summary>
public sealed class SaveBarrier : SaveChangesInterceptor
{
    private TaskCompletionSource? _release;
    private int _remaining;

    public void Expect(int competitors)
    {
        _release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _remaining = competitors;
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (_release is { } release)
        {
            if (Interlocked.Decrement(ref _remaining) == 0)
            {
                _release = null;
                release.SetResult();
            }

            // A competitor that fails before saving would otherwise leave the others waiting forever.
            await release.Task.WaitAsync(TimeSpan.FromSeconds(20), cancellationToken);
        }

        return result;
    }
}
