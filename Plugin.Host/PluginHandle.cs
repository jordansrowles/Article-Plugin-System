using Plugin.Abstractions;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Plugin.Host;

public sealed class PluginHandle : IAsyncDisposable
{
    private readonly PluginLoadContext _alc;
    private readonly string _shadowDirectory;
    private readonly IPlugin _plugin;
    private bool _disposed;

    public string Name => _plugin.Name;

    // Diagnostics/testing only. A WeakReference is safe to hold in the host.
    // Don't expose the ALC itself unless you enjoy unloading bugs.
    public WeakReference TrackUnloadability() => new(_alc, trackResurrection: true);

    private PluginHandle(PluginLoadContext alc, string shadowDirectory, IPlugin plugin)
    {
        _alc = alc;
        _shadowDirectory = shadowDirectory;
        _plugin = plugin;
    }

    public ValueTask<PluginResult> ExecuteAsync(PluginRequest request, CancellationToken cancellationToken)
    {
        if (_disposed) throw new ObjectDisposedException(nameof(PluginHandle));
        return _plugin.ExecuteAsync(request, cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;

        // Give plugin a chance to clean up. If you define a richer lifecycle interface,
        // call it here.
        if (_plugin is IAsyncDisposable ad)
            await ad.DisposeAsync();
        else if (_plugin is IDisposable d)
            d.Dispose();

        _alc.Unload();

        // NOTE: deleting the shadow directory is best-effort.
        // If something still has a handle open, deletion will fail on Windows.
        TryDeleteDirectory(_shadowDirectory);
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, recursive: true);
        }
        catch
        {
            // Ignore. If you care, log it.
        }
    }

    public static PluginHandle LoadFromPluginDirectory(string pluginDirectory)
    {
        var shadowDir = ShadowCopy.CreateShadowCopyDirectory(pluginDirectory);
        var mainAssemblyPath = FindPluginEntryAssemblyPath(pluginDirectory, shadowDir);
        return LoadFromAssemblyPath(mainAssemblyPath, shadowDir);
    }

    private static string FindPluginEntryAssemblyPath(string originalPluginDirectory, string shadowDir)
    {
        // Convention first: if the directory is "Acme.CsvCleaner", prefer "Acme.CsvCleaner.dll".
        var candidate = Path.Combine(shadowDir, $"{Path.GetFileName(originalPluginDirectory)}.dll");
        if (File.Exists(candidate))
            return candidate;

        // Otherwise, fall back to scanning for the assembly-level PluginManifest attribute.
        foreach (var dll in Directory.EnumerateFiles(shadowDir, "*.dll", SearchOption.TopDirectoryOnly))
        {
            if (PluginDiscovery.Discover(dll) is not null)
                return dll;
        }

        throw new InvalidOperationException(
            $"No plugin entry assembly found in '{originalPluginDirectory}'. " +
            "Either name the main DLL the same as the plugin folder, or add [assembly: PluginManifest(...)] to the plugin assembly.");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static PluginHandle LoadFromAssemblyPath(string pluginMainAssemblyPath, string shadowDir)
    {
        var alc = new PluginLoadContext(pluginMainAssemblyPath);

        var assembly = alc.LoadFromAssemblyPath(pluginMainAssemblyPath);
        var pluginType = FindPluginType(assembly);

        var plugin = (IPlugin)Activator.CreateInstance(pluginType)!;
        return new PluginHandle(alc, shadowDir, plugin);
    }

    private static Type FindPluginType(Assembly assembly)
    {
        var candidates = assembly
            .GetTypes()
            .Where(t => !t.IsAbstract && typeof(IPlugin).IsAssignableFrom(t))
            .ToList();

        if (candidates.Count == 0)
            throw new InvalidOperationException("No IPlugin implementation found.");

        if (candidates.Count > 1)
            throw new InvalidOperationException("Multiple IPlugin implementations found. Use an attribute or explicit entry point.");

        return candidates[0];
    }
}
