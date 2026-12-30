using Cekirdek;

namespace Testler;

internal sealed class BellekDepo<T> : IDepo<T>
{
    public List<T> Ogeler { get; } = [];

    public Task<IReadOnlyList<T>> OkuAsync(CancellationToken iptal = default)
        => Task.FromResult<IReadOnlyList<T>>([.. Ogeler]);

    public Task YazAsync(IReadOnlyList<T> ogeler, CancellationToken iptal = default)
    {
        Ogeler.Clear();
        Ogeler.AddRange(ogeler);
        return Task.CompletedTask;
    }
}
