using System.Runtime.CompilerServices;

namespace Plugin.Host;

public static class Unloadability
{
    public static bool UnloadAndVerify(Func<WeakReference> buildWeakRef, int maxAttempts = 10)
    {
        var weakRef = buildWeakRef();

        for (var i = 0; i < maxAttempts && weakRef.IsAlive; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        return !weakRef.IsAlive;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static WeakReference LoadThenUnload(string pluginDirectory)
    {
        var handle = PluginHandle.LoadFromPluginDirectory(pluginDirectory);

        // This is the key: hold only a weak reference to the ALC.
        var alcWeak = handle.TrackUnloadability();

        // Use the plugin so we don't only test the trivial case.
        handle.ExecuteAsync(new Plugin.Abstractions.PluginRequest("ping", new Dictionary<string, string>()), CancellationToken.None)
            .AsTask().GetAwaiter().GetResult();

        handle.DisposeAsync().AsTask().GetAwaiter().GetResult();
        return alcWeak;
    }
}
