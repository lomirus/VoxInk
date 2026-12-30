namespace VoxInk;

static class Devices
{
    [System.Runtime.InteropServices.DefaultDllImportSearchPaths(System.Runtime.InteropServices.DllImportSearchPath.System32)]
    [System.Runtime.InteropServices.DllImport("nvcuda.dll")] static extern int cuInit(uint flags);
    [System.Runtime.InteropServices.DefaultDllImportSearchPaths(System.Runtime.InteropServices.DllImportSearchPath.System32)]
    [System.Runtime.InteropServices.DllImport("nvcuda.dll")] static extern int cuDeviceGetCount(out int count);
    public static bool UseCuda()
    {
        if (File.Exists(Path.Combine(Assets.Root, "vulkan"))) return false;
        try { return cuInit(0) == 0 && cuDeviceGetCount(out var count) == 0 && count > 0; }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException) { return false; }
    }
}
