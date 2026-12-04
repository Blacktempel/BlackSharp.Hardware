// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Native;
using System.Diagnostics.CodeAnalysis;

namespace BlackSharp.Hardware.Network.Platform
{
    /// <summary>
    /// Accesses Windows Runtime names and Native Wi-Fi quality data.
    /// </summary>
    [ExcludeFromCodeCoverage]
    internal sealed class WindowsWirelessMetadataApi : IWindowsWirelessMetadataApi
    {
        #region Constructor

        /// <summary>
        /// Initializes the stateless Windows wireless adapter.
        /// </summary>
        private WindowsWirelessMetadataApi()
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Specifies version 2 of the Native Wi-Fi client API.
        /// </summary>
        private const uint WlanClientVersion                       = 2;

        /// <summary>
        /// Selects the WLAN_REALTIME_CONNECTION_QUALITY response.
        /// </summary>
        private const int  WlanIntfOpcodeRealtimeConnectionQuality = 19;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the stateless production adapter.
        /// </summary>
        internal static WindowsWirelessMetadataApi Instance { get; } = new();

        #endregion

        #region Public

        /// <inheritdoc/>
        public string ReadSSID(Guid interfaceID)
        {
            return WindowsWirelessNetworkNameReader.ReadSSID(interfaceID);
        }

        /// <inheritdoc/>
        public bool TryOpen(out IntPtr handle)
        {
            return WlanApi.WlanOpenHandle(WlanClientVersion, IntPtr.Zero, out _, out handle) == 0;
        }

        /// <inheritdoc/>
        public bool TryQueryRealtimeQuality(IntPtr handle, Guid interfaceID, out uint size, out IntPtr data)
        {
            return WlanApi.WlanQueryInterface(
                handle,
                ref interfaceID,
                WlanIntfOpcodeRealtimeConnectionQuality,
                IntPtr.Zero,
                out size,
                out data,
                out _) == 0;
        }

        /// <inheritdoc/>
        public void Free(IntPtr data)
        {
            WlanApi.WlanFreeMemory(data);
        }

        /// <inheritdoc/>
        public void Close(IntPtr handle)
        {
            WlanApi.WlanCloseHandle(handle, IntPtr.Zero);
        }

        #endregion
    }
}
