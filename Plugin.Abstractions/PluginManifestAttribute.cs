namespace Plugin.Abstractions;

[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false)]
public sealed class PluginManifestAttribute : Attribute
{
    public PluginManifestAttribute(string id, string version)
    {
        Id = id;
        Version = version;
    }

    public string Id { get; }
    public string Version { get; }
    public string? Description { get; init; }
}
