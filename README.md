# Plugin System Demo

This project demonstrates a production-ready plugin system in .NET based on the article "Real Plugin Systems in .NET: AssemblyLoadContext, Unloadability, and Reflection-Free Discovery".

## Projects

### Plugin.Abstractions

Contains the contract definitions that plugins implement:

- `IPlugin` interface
- `PluginRequest` and `PluginResult` records
- `PluginManifestAttribute` for metadata

### Plugin.Host

The core plugin loading infrastructure:

- `PluginLoadContext` - Collectible AssemblyLoadContext for isolated plugin loading
- `ShadowCopy` - Copies plugins to temporary directories to avoid file locks
- `PluginDiscovery` - Metadata-only discovery using System.Reflection.Metadata
- `PluginHandle` - Manages plugin lifecycle and unloading
- `PluginHost` - Orchestrates multiple plugins with thread-safety
- `Unloadability` - Testing utilities for verifying plugin unloading
- `NativeModules` - Windows-specific utilities for checking native DLL loading

### Plugin.Example

A simple example plugin implementation demonstrating:

- Implementation of `IPlugin` interface
- Use of `PluginManifestAttribute` for discovery
- Basic request/response handling

### Plugin.Advanced

A more complex example plugin demonstrating:

- Stateful plugin with call tracking
- Async operations with cancellation support
- JSON processing using System.Text.Json
- IAsyncDisposable implementation for cleanup

### Plugin.Demo

A console application that demonstrates:

1. **Plugin Discovery** - Scanning plugins without loading them
2. **Plugin Execution** - Loading and running a plugin
3. **Unloadability Testing** - Verifying that plugins can be unloaded
4. **PluginHost Orchestration** - Managing multiple plugins with thread-safety

## Building

```bash
dotnet build
```

## Running the Demo

```bash
cd Plugin.Demo/bin/Debug/net9.0
dotnet Plugin.Demo.dll
```

The demo automatically:

- Creates a `plugins` directory
- Discovers any plugins with the `[PluginManifest]` attribute
- Loads and executes them
- Tests unloadability
- Demonstrates the PluginHost API

## Creating Your Own Plugin

1. Create a new class library targeting .NET 9.0
2. Reference `Plugin.Abstractions`
3. Implement the `IPlugin` interface
4. Add the `[assembly: PluginManifest(...)]` attribute
5. Build and copy the output to a subdirectory in the plugins folder

Example:

```csharp
using Plugin.Abstractions;

[assembly: PluginManifest("MyPlugin", "1.0.0", Description = "My custom plugin")]

namespace MyPlugin;

public class MyPlugin : IPlugin
{
    public string Name => "My Plugin";

    public ValueTask<PluginResult> ExecuteAsync(PluginRequest request, CancellationToken cancellationToken)
    {
        var output = $"Processing: {request.Payload}";
        return ValueTask.FromResult(new PluginResult(true, output));
    }
}
```

## Key Features

### Shadow Copying

Plugins are copied to temporary directories before loading, allowing the original DLLs to be replaced without stopping the host.

### Collectible AssemblyLoadContext

Plugins are loaded into collectible contexts that can be unloaded, enabling hot-reload scenarios.

### Metadata-Only Discovery

Plugins are discovered by reading assembly metadata without loading them, avoiding file locks and module initialization.

### Type Isolation

The contract assembly (`Plugin.Abstractions`) is loaded in the default ALC, while plugin implementations are loaded in separate ALCs, preventing type identity issues.

### Thread-Safe Orchestration

The `PluginHost` class manages concurrent plugin access and reload operations safely.

## Limitations

- Native DLL dependencies may not unload cleanly (platform-specific behavior)
- Unloadability is best-effort and depends on not holding references to plugin types
- Some timing-sensitive scenarios may require multiple GC cycles to fully collect

## References

See the article "Real Plugin Systems in .NET" for detailed explanations of the architecture and implementation patterns.
