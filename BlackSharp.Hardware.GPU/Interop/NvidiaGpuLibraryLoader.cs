// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Native;
using System.Diagnostics.CodeAnalysis;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.GPU.Interop
{
    /// <summary>
    /// Loads NVAPI explicitly so a failed driver session can release and later remap the vendor DLL.
    /// </summary>
    [ExcludeFromCodeCoverage]
    internal static class NvidiaGpuLibraryLoader
    {
        #region Public

        /// <summary>
        /// Retrieves a native export from a loaded NVAPI module.
        /// </summary>
        /// <param name="libraryHandle">The handle of the loaded NVAPI library.</param>
        /// <param name="name">The native export name.</param>
        /// <returns>The export address, or zero when the library or export is unavailable.</returns>
        public static IntPtr GetExport(IntPtr libraryHandle, string name)
        {
            if (libraryHandle == IntPtr.Zero
             || string.IsNullOrWhiteSpace(name))
            {
                return IntPtr.Zero;
            }

            try
            {
                return Kernel32.GetProcAddress(libraryHandle, name);
            }
            catch
            {
                return IntPtr.Zero;
            }
        }

        /// <summary>
        /// Attempts to load the process-architecture-specific NVAPI module.
        /// </summary>
        /// <param name="libraryHandle">Receives the loaded module handle on success, or zero on failure.</param>
        /// <returns>Whether NVAPI was loaded successfully.</returns>
        public static bool TryLoad(out IntPtr libraryHandle)
        {
            libraryHandle = IntPtr.Zero;

            if (!PlatformOperatingSystem.IsWindows())
            {
                return false;
            }

            try
            {
                libraryHandle = WindowsGpuLibraryLoader.Load(WindowsGpuLibraryLoader.GetSystemLibraryPath(
                    Environment.Is64BitProcess ? "nvapi64.dll" : "nvapi.dll"));
            }
            catch
            {
                libraryHandle = IntPtr.Zero;
            }

            return libraryHandle != IntPtr.Zero;
        }

        /// <summary>
        /// Attempts to unload a previously loaded NVAPI module.
        /// </summary>
        /// <param name="libraryHandle">The module handle to release.</param>
        public static void TryUnload(IntPtr libraryHandle)
        {
            if (libraryHandle == IntPtr.Zero)
            {
                return;
            }

            try
            {
                Kernel32.FreeLibrary(libraryHandle);
            }
            catch
            {
                // The operating system will reclaim the mapping when the process exits if unloading is unavailable.
            }
        }

        #endregion
    }
}
