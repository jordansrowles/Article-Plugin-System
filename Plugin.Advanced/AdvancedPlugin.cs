using Plugin.Abstractions;
using System.Text.Json;

[assembly: PluginManifest("Plugin.Advanced", "2.0.0", Description = "Advanced plugin with JSON processing and state")]

namespace Plugin.Advanced;

public class AdvancedPlugin : IPlugin, IAsyncDisposable
{
    private readonly Dictionary<string, int> _callCount = new();
    private bool _disposed;

    public string Name => "Advanced Plugin";

    public async ValueTask<PluginResult> ExecuteAsync(PluginRequest request, CancellationToken cancellationToken)
    {
        if (_disposed) throw new ObjectDisposedException(nameof(AdvancedPlugin));

        // Track call count
        _callCount.TryGetValue(request.Payload, out var count);
        _callCount[request.Payload] = count + 1;

        // Simulate some async work
        await Task.Delay(100, cancellationToken);

        // Parse payload as JSON if it looks like JSON
        var parsedPayload = TryParseJson(request.Payload);

        var response = new
        {
            plugin = Name,
            callNumber = _callCount[request.Payload],
            originalPayload = request.Payload,
            parsedPayload = parsedPayload,
            parameters = request.Parameters,
            timestamp = DateTime.UtcNow
        };

        var output = JsonSerializer.Serialize(response, new JsonSerializerOptions { WriteIndented = true });
        return new PluginResult(true, output);
    }

    private static object? TryParseJson(string input)
    {
        try
        {
            return JsonSerializer.Deserialize<object>(input);
        }
        catch
        {
            return null;
        }
    }

    public ValueTask DisposeAsync()
    {
        if (_disposed) return ValueTask.CompletedTask;
        _disposed = true;

        Console.WriteLine($"[{Name}] Disposing. Total calls tracked: {_callCount.Count}");
        return ValueTask.CompletedTask;
    }
}
