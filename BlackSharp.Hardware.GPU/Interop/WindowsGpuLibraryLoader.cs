// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Native;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.GPU.Interop
{
    /// <summary>
    /// Loads optional Windows GPU libraries from protected absolute locations.
    /// </summary>
    internal static class WindowsGpuLibraryLoader
    {
        #region Internal

        /// <summary>
        /// Loads an absolute vendor library and resolves its dependencies only beside it and in System32.
        /// </summary>
        /// <param name="path">The fully qualified, normalized path of the vendor library.</param>
        /// <returns>The loaded module handle, or <see cref="IntPtr.Zero"/> when the path is rejected or loading fails.</returns>
        internal static IntPtr Load(string path)
        {
            if (!PlatformOperatingSystem.IsWindows()
             || string.IsNullOrWhiteSpace(path)
             || !Path.IsPathRooted(path)
             || !string.Equals(path, Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase))
            {
                return IntPtr.Zero;
            }

            return Kernel32.LoadLibraryEx(
                path,
                IntPtr.Zero,
                Kernel32.LOAD_LIBRARY_SEARCH_DLL_LOAD_DIR | Kernel32.LOAD_LIBRARY_SEARCH_SYSTEM32);
        }

        /// <summary>
        /// Resolves a library in the process-architecture-specific system directory supplied by the operating system.
        /// </summary>
        /// <param name="name">The library's file name.</param>
        /// <returns>The absolute library path, or an empty string when the system directory is unavailable.</returns>
        internal static string GetSystemLibraryPath(string name)
        {
            var systemDirectory = Environment.GetFolderPath(Environment.SpecialFolder.System);

            return string.IsNullOrWhiteSpace(systemDirectory) ? string.Empty : Path.Combine(systemDirectory, name);
        }

        /// <summary>
        /// Resolves NVML from the Windows system directory.
        /// </summary>
        /// <returns>The absolute system library path, or an empty collection when unavailable or on another platform.</returns>
        internal static IReadOnlyList<string> GetNvidiaManagementLibraryPaths()
        {
            if (!PlatformOperatingSystem.IsWindows())
            {
                return Array.Empty<string>();
            }

            var path = GetSystemLibraryPath("nvml.dll");

            if (string.IsNullOrWhiteSpace(path))
            {
                return Array.Empty<string>();
            }

            return new[]
            {
                path,
            };
        }

        #endregion
    }
}
