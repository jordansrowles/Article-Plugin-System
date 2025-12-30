using Plugin.Abstractions;
using Plugin.Host;

Console.WriteLine("=== Plugin System Demo ===\n");

// Setup plugin directory
var pluginRoot = Path.Combine(AppContext.BaseDirectory, "plugins");
Directory.CreateDirectory(pluginRoot);

Console.WriteLine($"Plugin root directory: {pluginRoot}");
Console.WriteLine("Note: Copy plugin DLLs to subdirectories in this folder.\n");

// Test 1: Discovery without loading
Console.WriteLine("Test 1: Plugin Discovery (metadata-only, no loading)");
Console.WriteLine("------------------------------------------------------");

var host = new PluginHost(pluginRoot);
var discovered = host.DiscoverAll().ToList();

if (discovered.Count == 0)
{
    Console.WriteLine("No plugins discovered.");
    Console.WriteLine("\nTo test this demo:");
    Console.WriteLine("1. Build the Plugin.Example project");
    Console.WriteLine("2. Copy the output to a subdirectory in the plugins folder");
    Console.WriteLine("3. Run this demo again\n");
}
else
{
    foreach (var plugin in discovered)
    {
        Console.WriteLine($"  ID: {plugin.Id}");
        Console.WriteLine($"  Version: {plugin.Version}");
        Console.WriteLine($"  Description: {plugin.Description ?? "(none)"}");
        Console.WriteLine($"  Path: {plugin.AssemblyPath}");
        Console.WriteLine($"  Dependencies: {string.Join(", ", plugin.AssemblyReferences)}");
        Console.WriteLine();
    }
}

// Test 2: Load and execute a plugin
if (discovered.Count > 0)
{
    Console.WriteLine("\nTest 2: Load and Execute Plugin");
    Console.WriteLine("--------------------------------");
    
    var firstPlugin = discovered[0];
    var pluginDir = Path.GetDirectoryName(firstPlugin.AssemblyPath)!;
    
    try
    {
        var handle = PluginHandle.LoadFromPluginDirectory(pluginDir);
        Console.WriteLine($"Loaded plugin: {handle.Name}");
        
        var request = new PluginRequest(
            "Hello from host!",
            new Dictionary<string, string>
            {
                ["timestamp"] = DateTime.UtcNow.ToString("o"),
                ["user"] = Environment.UserName
            });
        
        var result = await handle.ExecuteAsync(request, CancellationToken.None);
        
        Console.WriteLine($"Success: {result.Success}");
        Console.WriteLine($"Output:\n{result.Output}");
        
        // Test 3: Unloadability
        Console.WriteLine("\n\nTest 3: Unloadability Test");
        Console.WriteLine("---------------------------");
        
        var weakRef = handle.TrackUnloadability();
        Console.WriteLine($"Plugin loaded, ALC alive: {weakRef.IsAlive}");
        
        await handle.DisposeAsync();
        Console.WriteLine("DisposeAsync called");
        
        // Force GC
        for (int i = 0; i < 10 && weakRef.IsAlive; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
        
        Console.WriteLine($"After GC, ALC alive: {weakRef.IsAlive}");
        
        if (!weakRef.IsAlive)
        {
            Console.WriteLine("✓ Plugin successfully unloaded!");
        }
        else
        {
            Console.WriteLine("✗ Plugin ALC still alive (this can happen and is not always a leak)");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error: {ex.Message}");
    }
}

// Test 4: Use PluginHost for orchestration
if (discovered.Count > 0)
{
    Console.WriteLine("\n\nTest 4: PluginHost Orchestration");
    Console.WriteLine("----------------------------------");
    
    try
    {
        var firstPluginId = discovered[0].Id;
        
        var request = new PluginRequest("Test via PluginHost", new Dictionary<string, string>());
        var result = await host.ExecuteAsync(firstPluginId, request, CancellationToken.None);
        
        Console.WriteLine($"Executed plugin '{firstPluginId}' through PluginHost");
        Console.WriteLine($"Success: {result.Success}");
        Console.WriteLine($"Output: {result.Output}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error: {ex.Message}");
    }
    finally
    {
        await host.DisposeAsync();
    }
}

Console.WriteLine("\n=== Demo Complete ===");
