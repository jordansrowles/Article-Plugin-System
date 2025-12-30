using System.Collections.Concurrent;
using Plugin.Abstractions;

namespace Plugin.Host;

public sealed class PluginHost : IAsyncDisposable
{
    private readonly string _pluginRoot;
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();
    private readonly ConcurrentDictionary<string, PluginHandle> _loaded = new();

    public PluginHost(string pluginRoot)
    {
        _pluginRoot = pluginRoot;
    }

    public IEnumerable<DiscoveredPlugin> DiscoverAll()
    {
        foreach (var dll in Directory.EnumerateFiles(_pluginRoot, "*.dll", SearchOption.AllDirectories))
        {
            var discovered = PluginDiscovery.Discover(dll);
            if (discovered is not null)
                yield return discovered;
        }
    }

    public async ValueTask<PluginResult> ExecuteAsync(string pluginId, PluginRequest request, CancellationToken cancellationToken)
    {
        var gate = _locks.GetOrAdd(pluginId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);

        try
        {
            var handle = _loaded.GetOrAdd(pluginId, _ => Load(pluginId));
            return await handle.ExecuteAsync(request, cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    public async ValueTask ReloadAsync(string pluginId)
    {
        var gate = _locks.GetOrAdd(pluginId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync();

        try
        {
            if (_loaded.TryRemove(pluginId, out var existing))
                await existing.DisposeAsync();

            _loaded[pluginId] = Load(pluginId);
        }
        finally
        {
            gate.Release();
        }
    }

    private PluginHandle Load(string pluginId)
    {
        var pluginDir = Path.Combine(_pluginRoot, pluginId);
        if (!Directory.Exists(pluginDir))
            throw new DirectoryNotFoundException($"Plugin directory not found: {pluginDir}");

        return PluginHandle.LoadFromPluginDirectory(pluginDir);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var handle in _loaded.Values)
            await handle.DisposeAsync();

        foreach (var gate in _locks.Values)
            gate.Dispose();

        _loaded.Clear();
        _locks.Clear();
    }
}
