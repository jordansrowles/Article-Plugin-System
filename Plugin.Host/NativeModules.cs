using System.Runtime.InteropServices;

namespace Plugin.Host;

public static class NativeModules
{
    public static bool IsLoaded(string moduleName)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("NativeModules.IsLoaded is only supported on Windows.");
        }
        
        return GetModuleHandle(moduleName) != nint.Zero;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint GetModuleHandle(string lpModuleName);
}
