using Plugin.Abstractions;

[assembly: PluginManifest("Plugin.Example", "1.0.0", Description = "A simple example plugin")]

namespace Plugin.Example;

public class ExamplePlugin : IPlugin
{
    public string Name => "Example Plugin";

    public ValueTask<PluginResult> ExecuteAsync(PluginRequest request, CancellationToken cancellationToken)
    {
        var output = $"Example plugin received: {request.Payload}";
        
        if (request.Parameters.Count > 0)
        {
            output += "\nParameters:";
            foreach (var param in request.Parameters)
            {
                output += $"\n  {param.Key} = {param.Value}";
            }
        }

        return ValueTask.FromResult(new PluginResult(true, output));
    }
}
