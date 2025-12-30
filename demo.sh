#!/bin/bash
set -e

# Script to demonstrate plugin hot-reload
# This script runs the demo, then modifies a plugin and reloads it

echo "=== Plugin Hot Reload Demo ==="
echo ""
echo "This demonstrates the plugin system's ability to:"
echo "1. Load plugins dynamically"
echo "2. Unload plugins cleanly"
echo "3. Reload updated plugins without restarting the host"
echo ""

PLUGIN_DIR="Plugin.Demo/bin/Debug/net9.0/plugins"
EXAMPLE_DIR="$PLUGIN_DIR/Plugin.Example"

# First, ensure the plugin exists
if [ ! -f "$EXAMPLE_DIR/Plugin.Example.dll" ]; then
    echo "Setting up plugins directory..."
    mkdir -p "$EXAMPLE_DIR"
    cp Plugin.Example/bin/Debug/net9.0/Plugin.Example.dll "$EXAMPLE_DIR/"
    cp Plugin.Abstractions/bin/Debug/net9.0/Plugin.Abstractions.dll "$EXAMPLE_DIR/"
fi

echo "Initial run with discovered plugins:"
dotnet run --project Plugin.Demo/Plugin.Demo.csproj

echo ""
echo "---"
echo ""
echo "To test hot reload:"
echo "1. Modify Plugin.Example/ExamplePlugin.cs"
echo "2. Run: dotnet build Plugin.Example"
echo "3. Copy updated DLL to $EXAMPLE_DIR"
echo "4. Call PluginHost.ReloadAsync('Plugin.Example')"
echo ""
echo "The shadow copy mechanism ensures the original DLL can be replaced"
echo "while the plugin is loaded in memory."
