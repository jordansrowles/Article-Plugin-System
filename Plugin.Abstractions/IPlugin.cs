namespace Plugin.Abstractions;

public interface IPlugin
{
    string Name { get; }
    ValueTask<PluginResult> ExecuteAsync(PluginRequest request, CancellationToken cancellationToken);
}

public sealed record PluginRequest(string Payload, IReadOnlyDictionary<string, string> Parameters);
public sealed record PluginResult(bool Success, string Output);
