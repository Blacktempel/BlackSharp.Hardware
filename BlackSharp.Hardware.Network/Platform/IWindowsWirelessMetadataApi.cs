// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Network.Platform
{
    /// <summary>
    /// Obtains a wireless network name and accesses native Wi-Fi quality reports.
    /// </summary>
    internal interface IWindowsWirelessMetadataApi
    {
        #region Public

        /// <summary>
        /// Reads the connected wireless network name for an adapter.
        /// </summary>
        /// <param name="interfaceID">The adapter identifier.</param>
        /// <returns>The connected network name, or an empty value if unavailable.</returns>
        string ReadSSID(Guid interfaceID);

        /// <summary>
        /// Opens the native Wi-Fi client.
        /// </summary>
        /// <param name="handle">Receives the client handle.</param>
        /// <returns>Whether the native client opened successfully.</returns>
        bool TryOpen(out IntPtr handle);

        /// <summary>
        /// Queries the realtime association quality report.
        /// </summary>
        /// <param name="handle">The native client handle.</param>
        /// <param name="interfaceID">The adapter identifier.</param>
        /// <param name="size">Receives the available report length in bytes.</param>
        /// <param name="data">Receives the native report buffer, when allocated.</param>
        /// <returns>Whether the report was retrieved.</returns>
        bool TryQueryRealtimeQuality(IntPtr handle, Guid interfaceID, out uint size, out IntPtr data);

        /// <summary>
        /// Releases the native report buffer.
        /// </summary>
        /// <param name="data">The allocated report buffer.</param>
        void Free(IntPtr data);

        /// <summary>
        /// Closes the native Wi-Fi client handle.
        /// </summary>
        /// <param name="handle">The opened client handle.</param>
        void Close(IntPtr handle);

        #endregion
    }
}
