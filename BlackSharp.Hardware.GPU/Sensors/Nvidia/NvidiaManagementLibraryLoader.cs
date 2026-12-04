// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Linux.Native;
using BlackSharp.Hardware.GPU.Interop;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;
using WindowsKernel32 = BlackSharp.Core.Interop.Windows.Native.Kernel32;

namespace BlackSharp.Hardware.GPU.Sensors.Nvidia
{
    /// <summary>
    /// Provides the NVIDIA management library loader implementation used by the hardware monitoring system.
    /// </summary>
    [ExcludeFromCodeCoverage]
    internal static class NvidiaManagementLibraryLoader
    {
        #region Fields

        /// <summary>
        /// Defines the fixed rtld now value used by this component.
        /// </summary>
        private const int RtldNow = 2;

        #endregion

        #region Public

        /// <summary>
        /// Retrieves export.
        /// </summary>
        /// <param name="libraryHandle">The library handle used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The requested export.</returns>
        public static IntPtr GetExport(IntPtr libraryHandle, string name)
        {
            if (libraryHandle == IntPtr.Zero
             || string.IsNullOrWhiteSpace(name))
            {
                return IntPtr.Zero;
            }

            try
            {
                // Resolve exports through the platform loader because the native handle type is shared by both paths.
                if (PlatformOperatingSystem.IsWindows())
                {
                    return WindowsKernel32.GetProcAddress(libraryHandle, name);
                }

                if (PlatformOperatingSystem.IsLinux())
                {
                    return GetLinuxExport(libraryHandle, name);
                }
            }
            catch
            {
                // Missing or incompatible NVML exports mean unsupported telemetry, not a fatal monitor failure.
            }

            return IntPtr.Zero;
        }

        /// <summary>
        /// Attempts to load.
        /// </summary>
        /// <param name="libraryHandle">When this method returns, contains the library handle result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryLoad(out IntPtr libraryHandle)
        {
            libraryHandle = IntPtr.Zero;

            OSPlatform platform;

            if (PlatformOperatingSystem.IsWindows())
            {
                platform = OSPlatform.Windows;
            }
            else if (PlatformOperatingSystem.IsLinux())
            {
                platform = OSPlatform.Linux;
            }
            else
            {
                return false;
            }

            // Try each platform-specific NVML location until one library loads successfully.
            foreach (var candidate in GetLibraryCandidates(platform))
            {
                // Windows resolves NVML only from System32. A missing or incompatible optional library
                // leaves NVML unavailable without interrupting the other monitoring backends.
                try
                {
                    libraryHandle = platform == OSPlatform.Windows
                        ? WindowsGpuLibraryLoader.Load(candidate)
                        : OpenLinuxLibrary(candidate);
                }
                catch
                {
                    libraryHandle = IntPtr.Zero;
                }

                if (libraryHandle != IntPtr.Zero)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Attempts to unload a previously loaded NVML module.
        /// </summary>
        /// <param name="libraryHandle">The native library handle to release.</param>
        public static void TryUnload(IntPtr libraryHandle)
        {
            if (libraryHandle == IntPtr.Zero)
            {
                return;
            }

            try
            {
                if (PlatformOperatingSystem.IsWindows())
                {
                    WindowsKernel32.FreeLibrary(libraryHandle);
                }
                else if (PlatformOperatingSystem.IsLinux())
                {
                    CloseLinuxLibrary(libraryHandle);
                }
            }
            catch
            {
                // The operating system will reclaim the mapping when the process exits if unloading is unavailable.
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Retrieves the Windows system-library path or the standard Linux NVML sonames.
        /// </summary>
        /// <param name="platform">The platform whose native library locations are requested.</param>
        /// <returns>The permitted library candidates, or an empty collection on an unsupported platform.</returns>
        internal static IReadOnlyList<string> GetLibraryCandidates(OSPlatform platform)
        {
            if (platform == OSPlatform.Windows)
            {
                return WindowsGpuLibraryLoader.GetNvidiaManagementLibraryPaths();
            }

            if (platform == OSPlatform.Linux)
            {
                return new[]
                {
                    "libnvidia-ml.so.1",
                    "libnvidia-ml.so",
                };
            }

            return Array.Empty<string>();
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves Linux export.
        /// </summary>
        /// <param name="libraryHandle">The library handle used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The requested Linux export.</returns>
        private static IntPtr GetLinuxExport(IntPtr libraryHandle, string name)
        {
            try
            {
                return LibDl.dlsym(libraryHandle, name);
            }
            catch (DllNotFoundException)
            {
                // Some Linux runtimes export dlopen/dlsym only through libc rather than a separate libdl soname.
                return LibDl.dlsymLibC(libraryHandle, name);
            }
            catch (EntryPointNotFoundException)
            {
                return LibDl.dlsymLibC(libraryHandle, name);
            }
        }

        /// <summary>
        /// Closes Linux library.
        /// </summary>
        /// <param name="libraryHandle">The native library handle to release.</param>
        private static void CloseLinuxLibrary(IntPtr libraryHandle)
        {
            try
            {
                LibDl.dlclose(libraryHandle);
            }
            catch (DllNotFoundException)
            {
                LibDl.dlcloseLibC(libraryHandle);
            }
            catch (EntryPointNotFoundException)
            {
                LibDl.dlcloseLibC(libraryHandle);
            }
        }

        /// <summary>
        /// Opens Linux library.
        /// </summary>
        /// <param name="fileName">The file name used by the operation.</param>
        /// <returns>The value produced by open Linux library.</returns>
        private static IntPtr OpenLinuxLibrary(string fileName)
        {
            try
            {
                return LibDl.dlopen(fileName, RtldNow);
            }
            catch (DllNotFoundException)
            {
                // Match the symbol lookup fallback above for distributions where libdl is folded into libc.
                return LibDl.dlopenLibC(fileName, RtldNow);
            }
            catch (EntryPointNotFoundException)
            {
                return LibDl.dlopenLibC(fileName, RtldNow);
            }
        }

        #endregion
    }
}
