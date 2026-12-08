using Microsoft.EntityFrameworkCore.Diagnostics;

namespace CountrySubmission.IntegrationTests.Infrastructure;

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

            await release.Task.WaitAsync(TimeSpan.FromSeconds(20), cancellationToken);
        }

        return result;
    }
}
