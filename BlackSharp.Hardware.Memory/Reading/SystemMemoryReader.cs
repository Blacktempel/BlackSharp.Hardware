// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Converters;
using BlackSharp.Core.Converters.Enums;
using BlackSharp.Hardware.Memory.Models;
using System.Globalization;
using System.Runtime.InteropServices;
using Kernel32       = BlackSharp.Core.Interop.Windows.Native.Kernel32;
using MemoryStatusEx = BlackSharp.Core.Interop.Windows.Structures.MemoryStatusEx;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Memory.Reading
{
    /// <summary>
    /// Reads system memory data from the underlying device or platform.
    /// </summary>
    public sealed class SystemMemoryReader : ISystemMemoryReader
    {
        #region Public

        /// <summary>
        /// Processes read for the system memory component.
        /// </summary>
        /// <returns>The value produced by read.</returns>
        public SystemMemorySnapshot Read()
        {
            if (PlatformOperatingSystem.IsWindows()
             && TryReadWindows(out var windowsSnapshot))
            {
                return windowsSnapshot;
            }

            if (PlatformOperatingSystem.IsLinux()
             && TryReadLinux("/proc/meminfo", out var linuxSnapshot))
            {
                return linuxSnapshot;
            }

            return new SystemMemorySnapshot(null, null, null, null, DateTime.UtcNow);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Retrieves mem info bytes.
        /// </summary>
        /// <param name="values">The values used by the operation.</param>
        /// <param name="key">The key used by the operation.</param>
        /// <returns>The requested mem info bytes.</returns>
        internal static ulong? GetMemInfoBytes(Dictionary<string, ulong> values, string key)
        {
            return values.TryGetValue(key, out var value)
                 ? (ulong)DataUnitConverter.ToByte(value, DataUnit.KibiByte)
                 : null;
        }

        /// <summary>
        /// Retrieves Linux physical free bytes.
        /// </summary>
        /// <param name="values">The values used by the operation.</param>
        /// <returns>The requested Linux physical free bytes.</returns>
        internal static ulong? GetLinuxPhysicalFreeBytes(Dictionary<string, ulong> values)
        {
            // Modern kernels calculate MemAvailable using reclaim costs and watermarks, making it more accurate than a
            // userspace estimate. Prefer it whenever the field is present.
            var available = GetMemInfoBytes(values, "MemAvailable");

            if (available.HasValue)
            {
                return available;
            }

            ulong freeKilobytes = 0;
            bool  hasFreeData   = false;

            // Older kernels require the traditional approximation: immediately free pages plus reclaimable caches.
            if (values.TryGetValue("MemFree", out var memoryFree))
            {
                freeKilobytes += memoryFree;
                hasFreeData   = true;
            }

            if (values.TryGetValue("Buffers", out var buffers))
            {
                freeKilobytes += buffers;
                hasFreeData   = true;
            }

            if (values.TryGetValue("Cached", out var cached))
            {
                freeKilobytes += cached;
                hasFreeData   = true;
            }

            if (values.TryGetValue("SReclaimable", out var reclaimable))
            {
                freeKilobytes += reclaimable;
                hasFreeData   = true;
            }

            if (values.TryGetValue("Shmem", out var sharedMemory) && freeKilobytes >= sharedMemory)
            {
                // Shared memory is reported as part of Cached but is not generally reclaimable, so subtract it once.
                freeKilobytes -= sharedMemory;
            }

            return hasFreeData
                 ? checked((ulong)DataUnitConverter.ToByte(freeKilobytes, DataUnit.KibiByte))
                 : null;
        }

        /// <summary>
        /// Parses Linux memory info.
        /// </summary>
        /// <param name="lines">The lines used by the operation.</param>
        /// <returns>The parsed Linux memory info value.</returns>
        internal static Dictionary<string, ulong> ParseLinuxMemoryInfo(string[] lines)
        {
            var result = new Dictionary<string, ulong>(StringComparer.Ordinal);

            // Parse each meminfo line into its key and normalized byte count when the numeric field is valid.
            foreach (var line in lines ?? Array.Empty<string>())
            {
                // /proc/meminfo uses "Name: value unit"; retain the key and numeric portion only.
                var separatorIndex = line.IndexOf(':');

                if (separatorIndex <= 0)
                {
                    continue;
                }

                var key        = line.Substring(0, separatorIndex);
                var valueText  = line.Substring(separatorIndex + 1).Trim();
                var spaceIndex = valueText.IndexOf(' ');

                if (spaceIndex >= 0)
                {
                    valueText = valueText.Substring(0, spaceIndex);
                }

                // Include fields with parseable unsigned values.
                if (ulong.TryParse(valueText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
                {
                    result[key] = value;
                }
            }

            return result;
        }

        /// <summary>
        /// Reads physical and swap totals from a Linux memory-information file.
        /// </summary>
        /// <param name="memoryInfoPath">The memory-information file path.</param>
        /// <param name="snapshot">Receives the parsed snapshot, or null when the file cannot be read.</param>
        /// <returns>Whether at least one memory value was available.</returns>
        internal static bool TryReadLinux(string memoryInfoPath, out SystemMemorySnapshot snapshot)
        {
            snapshot = null;

            try
            {
                var values        = ParseLinuxMemoryInfo(File.ReadAllLines(memoryInfoPath));
                var physicalTotal = GetMemInfoBytes(values, "MemTotal");
                var physicalFree  = GetLinuxPhysicalFreeBytes(values);
                var virtualTotal  = GetMemInfoBytes(values, "SwapTotal");
                var virtualFree   = GetMemInfoBytes(values, "SwapFree" );

                snapshot = new SystemMemorySnapshot(physicalTotal, physicalFree, virtualTotal, virtualFree, DateTime.UtcNow);

                return snapshot.HasAnyData;
            }
            catch
            {
                return false;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Attempts to read Windows.
        /// </summary>
        /// <param name="snapshot">When this method returns, contains the snapshot result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadWindows(out SystemMemorySnapshot snapshot)
        {
            snapshot = null;

            try
            {
                var status = new MemoryStatusEx
                {
                    Length = (uint)Marshal.SizeOf<MemoryStatusEx>(),
                };

                if (!Kernel32.GlobalMemoryStatusEx(ref status))
                {
                    return false;
                }

                snapshot = new SystemMemorySnapshot(
                    status.TotalPhysical,
                    status.AvailablePhysical,
                    status.TotalPageFile,
                    status.AvailablePageFile,
                    DateTime.UtcNow);

                return snapshot.HasAnyData;
            }
            catch
            {
                return false;
            }
        }

        #endregion
    }
}
