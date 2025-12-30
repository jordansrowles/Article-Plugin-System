namespace Plugin.Host;

public static class ShadowCopy
{
    public static string CreateShadowCopyDirectory(string pluginDirectory)
    {
        var shadowRoot = Path.Combine(Path.GetTempPath(), "PluginShadows");
        Directory.CreateDirectory(shadowRoot);

        var shadowDir = Path.Combine(
            shadowRoot,
            $"{Path.GetFileName(pluginDirectory)}_{DateTimeOffset.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}");

        CopyDirectory(pluginDirectory, shadowDir);
        return shadowDir;
    }

    private static void CopyDirectory(string source, string dest)
    {
        Directory.CreateDirectory(dest);

        foreach (var file in Directory.GetFiles(source))
        {
            File.Copy(file, Path.Combine(dest, Path.GetFileName(file)), overwrite: true);
        }

        foreach (var dir in Directory.GetDirectories(source))
        {
            CopyDirectory(dir, Path.Combine(dest, Path.GetFileName(dir)));
        }
    }
}
