using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Internal;
using Microsoft.Extensions.Options;

namespace Api.Tests;

internal sealed class TestAnswerCache : IDistributedCache, ISystemClock
{
    private readonly MemoryDistributedCache store;

    public TestAnswerCache()
    {
        store = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions { Clock = this }));
    }

    public DateTimeOffset UtcNow { get; set; } = DateTimeOffset.UtcNow;
    public string? LastKey { get; private set; }
    public int Writes { get; private set; }
    public Func<Task<byte[]?>>? ReadOverride { get; set; }
    public Func<Task>? WriteOverride { get; set; }

    public Task<byte[]?> GetAsync(string key, CancellationToken token = default) =>
        ReadOverride?.Invoke() ?? store.GetAsync(key, token);

    public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
    {
        Writes++;
        LastKey = key;
        return WriteOverride?.Invoke() ?? store.SetAsync(key, value, options, token);
    }

    public byte[]? Get(string key) => store.Get(key);
    public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => store.Set(key, value, options);
    public void Remove(string key) => store.Remove(key);
    public Task RemoveAsync(string key, CancellationToken token = default) => store.RemoveAsync(key, token);
    public void Refresh(string key) => store.Refresh(key);
    public Task RefreshAsync(string key, CancellationToken token = default) => store.RefreshAsync(key, token);
}
