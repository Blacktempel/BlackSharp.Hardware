// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Structures;
using BlackSharp.Hardware.GPU.Models;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Windows
{
    /// <summary>
    /// Matches SetupAPI display devices to Windows display adapter LUIDs and physical indices.
    /// </summary>
    internal static class WindowsWddmAdapterDiscovery
    {
        #region Fields

        /// <summary>
        /// Names the system library that exposes the display kernel thunk functions.
        /// </summary>
        private const string LibraryName = "gdi32.dll";

        /// <summary>
        /// Limits the number of adapter handles or physical indices in a single enumeration.
        /// </summary>
        private const uint MaximumAdapters = 256;

        /// <summary>
        /// Sets the PnP registry key buffer capacity in UTF-16 code units.
        /// </summary>
        private const int PnpKeyCapacity = 512;

        /// <summary>
        /// Selects the query for the logical adapter's capabilities.
        /// </summary>
        private const uint QueryAdapterType = 15;

        /// <summary>
        /// Selects the native RenderSupported capability flag.
        /// </summary>
        private const uint RenderSupported = 1;

        /// <summary>
        /// Selects the physical adapter count query.
        /// </summary>
        private const uint QueryPhysicalAdapterCount = 30;

        /// <summary>
        /// Selects the physical adapter PnP key query.
        /// </summary>
        private const uint QueryPhysicalAdapterPnpKey = 41;

        /// <summary>
        /// Selects the hardware PnP registry key.
        /// </summary>
        private const uint HardwarePnpKey = 1;

        /// <summary>
        /// Selects the software PnP registry key.
        /// </summary>
        private const uint SoftwarePnpKey = 2;

        #endregion

        #region Internal

        /// <summary>
        /// Adds WDDM adapter identities to display devices with matching PnP registry keys.
        /// </summary>
        /// <param name="devices">The enumerated SetupAPI display device identities to update.</param>
        [ExcludeFromCodeCoverage]
        internal static void MapAdapters(IReadOnlyList<GPUDeviceIdentity> devices)
        {
            try
            {
                AdapterEnumeration request = default;

                // Query the adapter count used to size the result array.
                if (D3DKMTEnumAdapters2(ref request) < 0 || request.Count == 0 || request.Count > MaximumAdapters)
                {
                    return;
                }

                var adapters = new AdapterInfo[request.Count];
                var storage = GCHandle.Alloc(adapters, GCHandleType.Pinned);

                try
                {
                    request.Adapters = storage.AddrOfPinnedObject();

                    if (D3DKMTEnumAdapters2(ref request) < 0)
                    {
                        return;
                    }

                    var matched = new HashSet<GPUDeviceIdentity>();

                    // Query physical device mappings for each returned adapter handle.
                    for (int index = 0; index < Math.Min(request.Count, (uint)adapters.Length); ++index)
                    {
                        var adapter = adapters[index];

                        if (adapter.Handle != 0)
                        {
                            MapPhysicalAdapters(adapter, devices, matched);
                        }
                    }
                }
                finally
                {
                    // Close each nonzero adapter handle stored in the result array.
                    foreach (var adapter in adapters)
                    {
                        if (adapter.Handle != 0)
                        {
                            uint handle = adapter.Handle;
                            D3DKMTCloseAdapter(ref handle);
                        }
                    }

                    storage.Free();
                }
            }
            catch (EntryPointNotFoundException)
            {
            }
            catch (DllNotFoundException)
            {
            }
        }

        /// <summary>
        /// Combines the two 32-bit parts of a Windows LUID.
        /// </summary>
        /// <param name="luid">The native LUID.</param>
        /// <returns>The combined 64-bit identifier.</returns>
        internal static ulong CombineLuid(DisplayConfigLuid luid)
        {
            return ((ulong)unchecked((uint)luid.HighPart) << 32) | luid.LowPart;
        }

        /// <summary>
        /// Compares a PnP registry key with its SetupAPI identifier using case-insensitive matching.
        /// </summary>
        /// <param name="registryKey">The key returned by D3DKMT.</param>
        /// <param name="relativeKey">The device instance ID or driver key returned by SetupAPI.</param>
        /// <param name="rootMarker">The delimited registry subtree marker used to locate the relative key.</param>
        /// <returns><see langword="true"/> when the original key or its relative path matches the identifier; otherwise, <see langword="false"/>.</returns>
        internal static bool MatchesPnpKey(string registryKey, string relativeKey, string rootMarker)
        {
            if (string.IsNullOrWhiteSpace(registryKey) || string.IsNullOrWhiteSpace(relativeKey))
            {
                return false;
            }

            if (string.Equals(registryKey, relativeKey, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var markerIndex = registryKey.IndexOf(rootMarker, StringComparison.OrdinalIgnoreCase);

            if (markerIndex < 0)
            {
                return false;
            }

            var relativePath = registryKey.Substring(markerIndex + rootMarker.Length);
            const string deviceParametersSuffix = @"\Device Parameters";

            if (relativePath.EndsWith(deviceParametersSuffix, StringComparison.OrdinalIgnoreCase))
            {
                relativePath = relativePath.Substring(0, relativePath.Length - deviceParametersSuffix.Length);
            }

            return string.Equals(relativePath, relativeKey, StringComparison.OrdinalIgnoreCase);
        }

        #endregion

        #region Private

        /// <summary>
        /// Matches the physical members of a rendering adapter to their SetupAPI devices.
        /// </summary>
        /// <param name="adapter">The open WDDM adapter.</param>
        /// <param name="devices">The SetupAPI devices whose WDDM identities may be updated.</param>
        /// <param name="matched">The set that tracks devices matched during adapter enumeration.</param>
        [ExcludeFromCodeCoverage]
        private static void MapPhysicalAdapters(AdapterInfo adapter, IReadOnlyList<GPUDeviceIdentity> devices, HashSet<GPUDeviceIdentity> matched)
        {
            var countStorage = Marshal.AllocHGlobal(sizeof(uint));
            try
            {
                var request = new AdapterQuery
                {
                    Handle = adapter.Handle,
                    Type   = QueryAdapterType,
                    Data   = countStorage,
                    Size   = sizeof(uint),
                };

                // Query the logical adapter type and require rendering support.
                if (D3DKMTQueryAdapterInfo(ref request) < 0
                 || (unchecked((uint)Marshal.ReadInt32(countStorage)) & RenderSupported) == 0)
                {
                    return;
                }

                request.Type = QueryPhysicalAdapterCount;

                if (D3DKMTQueryAdapterInfo(ref request) < 0)
                {
                    return;
                }

                var count = unchecked((uint)Marshal.ReadInt32(countStorage));

                if (count == 0 || count > MaximumAdapters)
                {
                    return;
                }

                // Match each physical member by its hardware key or its software key.
                for (uint index = 0; index < count; ++index)
                {
                    var hardwareKey = QueryPnpKey(adapter.Handle, index, HardwarePnpKey);

                    var device = devices.FirstOrDefault(candidate => MatchesPnpKey(hardwareKey, candidate.DeviceInstanceID, @"\Enum\"));

                    if (device == null)
                    {
                        var softwareKey = QueryPnpKey(adapter.Handle, index, SoftwarePnpKey);

                        device = devices.FirstOrDefault(candidate => MatchesPnpKey(softwareKey, candidate.DriverKey, @"\Control\Class\"));
                    }

                    if (device != null)
                    {
                        var luid = CombineLuid(adapter.Luid);

                        if (matched.Add(device))
                        {
                            device.WindowsAdapter = new WindowsGPUAdapterIdentity(luid, index);
                        }
                        else if (device.WindowsAdapter.HasValue
                              && (device.WindowsAdapter.Value.Luid != luid || device.WindowsAdapter.Value.PhysicalIndex != index))
                        {
                            // Clear the WDDM identity when the rendering adapters disagree.
                            device.WindowsAdapter = null;
                        }
                    }
                }
            }
            finally
            {
                Marshal.FreeHGlobal(countStorage);
            }
        }

        /// <summary>
        /// Reads the selected PnP key for one physical member of a WDDM adapter.
        /// </summary>
        /// <param name="handle">The open adapter handle.</param>
        /// <param name="physicalIndex">The physical member index.</param>
        /// <param name="keyType">The hardware or software PnP key selector.</param>
        /// <returns>The registry key with trailing NULs removed, or an empty string if the query fails or reports an invalid length.</returns>
        [ExcludeFromCodeCoverage]
        private static string QueryPnpKey(uint handle, uint physicalIndex, uint keyType)
        {
            var key   = new char[PnpKeyCapacity];
            var count = new uint[] { PnpKeyCapacity };

            var keyStorage   = GCHandle.Alloc(key  , GCHandleType.Pinned);
            var countStorage = GCHandle.Alloc(count, GCHandleType.Pinned);

            var data = Marshal.AllocHGlobal(Marshal.SizeOf<PnpKeyQuery>());

            try
            {
                var keyQuery = new PnpKeyQuery
                {
                    PhysicalIndex = physicalIndex,
                    KeyType       = keyType,
                    Destination   = keyStorage.AddrOfPinnedObject(),
                    Capacity      = countStorage.AddrOfPinnedObject(),
                };

                Marshal.StructureToPtr(keyQuery, data, false);

                var adapterQuery = new AdapterQuery
                {
                    Handle = handle,
                    Type   = QueryPhysicalAdapterPnpKey,
                    Data   = data,
                    Size   = (uint)Marshal.SizeOf<PnpKeyQuery>(),
                };

                if (D3DKMTQueryAdapterInfo(ref adapterQuery) < 0 || count[0] == 0 || count[0] > key.Length)
                {
                    return string.Empty;
                }

                return new string(key, 0, (int)count[0]).TrimEnd('\0');
            }
            finally
            {
                Marshal.FreeHGlobal(data);

                countStorage.Free();
                keyStorage.Free();
            }
        }

        /// <summary>
        /// Enumerates WDDM adapters and opens the returned adapter handles.
        /// </summary>
        /// <param name="request">The count and output array for the adapters.</param>
        /// <returns>The native NTSTATUS.</returns>
        [DllImport(LibraryName)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int D3DKMTEnumAdapters2(ref AdapterEnumeration request);

        /// <summary>
        /// Queries the selected property of an open WDDM adapter.
        /// </summary>
        /// <param name="request">The adapter handle, query type, and query buffer.</param>
        /// <returns>The native NTSTATUS.</returns>
        [DllImport(LibraryName)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int D3DKMTQueryAdapterInfo(ref AdapterQuery request);

        /// <summary>
        /// Closes an adapter handle returned by WDDM.
        /// </summary>
        /// <param name="handle">The adapter handle to close.</param>
        /// <returns>The native NTSTATUS.</returns>
        [DllImport(LibraryName)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int D3DKMTCloseAdapter(ref uint handle);

        #endregion

        #region Nested Types

        /// <summary>
        /// Carries the WDDM adapter array and its element count.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct AdapterEnumeration
        {
            #region Fields

            /// <summary>
            /// Stores the capacity or returned count of the adapter array.
            /// </summary>
            public uint Count;

            /// <summary>
            /// Points to the native adapter array, or is zero for a count-only query.
            /// </summary>
            public IntPtr Adapters;

            #endregion
        }

        /// <summary>
        /// Carries the native enumeration result for one WDDM adapter.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct AdapterInfo
        {
            #region Fields

            /// <summary>
            /// Stores the handle used to query and close the adapter.
            /// </summary>
            public uint Handle;

            /// <summary>
            /// Stores the logical adapter's locally unique identifier.
            /// </summary>
            public DisplayConfigLuid Luid;

            /// <summary>
            /// Stores the number of video presentation sources.
            /// </summary>
            public uint NumberOfSources;

            /// <summary>
            /// Stores the native Boolean that specifies preferred present regions.
            /// </summary>
            public int PrecisePresentRegionsPreferred;

            #endregion
        }

        /// <summary>
        /// Carries a D3DKMT adapter information query.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct AdapterQuery
        {
            #region Fields

            /// <summary>
            /// Stores the handle of the adapter to query.
            /// </summary>
            public uint Handle;

            /// <summary>
            /// Stores the query selector.
            /// </summary>
            public uint Type;

            /// <summary>
            /// Points to the native request or output buffer.
            /// </summary>
            public IntPtr Data;

            /// <summary>
            /// Stores the buffer size in bytes.
            /// </summary>
            public uint Size;

            #endregion
        }

        /// <summary>
        /// Carries the request for a physical adapter registry key.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct PnpKeyQuery
        {
            #region Fields

            /// <summary>
            /// Stores the physical index within the linked adapter.
            /// </summary>
            public uint PhysicalIndex;

            /// <summary>
            /// Stores the hardware or software registry key selector.
            /// </summary>
            public uint KeyType;

            /// <summary>
            /// Points to the UTF-16 destination buffer.
            /// </summary>
            public IntPtr Destination;

            /// <summary>
            /// Points to the buffer capacity or returned length, in UTF-16 characters.
            /// </summary>
            public IntPtr Capacity;

            #endregion
        }

        #endregion
    }
}
