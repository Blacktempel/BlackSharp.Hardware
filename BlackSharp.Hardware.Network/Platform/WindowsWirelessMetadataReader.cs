// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Converters;
using BlackSharp.Core.Converters.Enums;
using BlackSharp.Hardware.Network.Models;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Network.Platform
{
    /// <summary>
    /// Reads the connected SSID and realtime quality of a Windows WLAN adapter.
    /// </summary>
    internal static class WindowsWirelessMetadataReader
    {
        #region Public

        /// <summary>
        /// Adds WLAN metadata for the adapter identified by the snapshot GUID.
        /// </summary>
        /// <param name="snapshot">The snapshot to enrich when WLAN metadata is available.</param>
        public static void Enrich(NetworkInterfaceSnapshot snapshot)
        {
            Enrich(snapshot, WindowsWirelessMetadataApi.Instance);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Adds the connected network name and the readable association data to the given wireless snapshot.
        /// </summary>
        /// <param name="snapshot">The adapter snapshot to update.</param>
        /// <param name="api">The source of wireless association data.</param>
        internal static void Enrich(NetworkInterfaceSnapshot snapshot, IWindowsWirelessMetadataApi api)
        {
            if (snapshot == null
             || snapshot.InterfaceType != NetworkInterfaceType.Wireless80211
             || !Guid.TryParse(snapshot.ID, out var interfaceID))
            {
                return;
            }

            var networkName = api.ReadSSID(interfaceID);

            if (!string.IsNullOrEmpty(networkName))
            {
                snapshot.WirelessNetworkName = networkName;
            }

            ReadConnectionQuality(api, interfaceID, snapshot);
        }

        /// <summary>
        /// Applies signal quality and positive link rates from a Native Wi-Fi response header.
        /// </summary>
        /// <param name="data">A pointer to the WLAN_REALTIME_CONNECTION_QUALITY response.</param>
        /// <param name="dataSize">The available response size in bytes.</param>
        /// <param name="snapshot">The destination for the signal quality and link rates in bits per second.</param>
        internal static void ApplyConnectionQuality(IntPtr data, uint dataSize, NetworkInterfaceSnapshot snapshot)
        {
            if (data == IntPtr.Zero || dataSize < Marshal.SizeOf<WlanRealtimeConnectionQualityHeader>())
            {
                return;
            }

            // The fixed header contains the connection-wide values; the variable tail describes individual links.
            var quality = Marshal.PtrToStructure<WlanRealtimeConnectionQualityHeader>(data);

            snapshot.WirelessSignalQualityPercent = Math.Min(100U, quality.LinkQuality);

            if (quality.ReceiveRateKilobitsPerSecond > 0)
            {
                snapshot.ReceiveLinkSpeedBitsPerSecond = (long)DataUnitConverter.ToBit(quality.ReceiveRateKilobitsPerSecond, DataUnit.KiloBit);
            }

            if (quality.TransmitRateKilobitsPerSecond > 0)
            {
                snapshot.TransmitLinkSpeedBitsPerSecond = (long)DataUnitConverter.ToBit(quality.TransmitRateKilobitsPerSecond, DataUnit.KiloBit);
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Queries the adapter's realtime WLAN connection quality and applies the returned values.
        /// </summary>
        /// <param name="api">The native Wi-Fi client API.</param>
        /// <param name="interfaceID">The GUID of the WLAN adapter.</param>
        /// <param name="snapshot">The destination for the signal quality and link rates.</param>
        private static void ReadConnectionQuality(IWindowsWirelessMetadataApi api, Guid interfaceID, NetworkInterfaceSnapshot snapshot)
        {
            var clientHandle = IntPtr.Zero;
            var data         = IntPtr.Zero;

            try
            {
                if (!api.TryOpen(out clientHandle) || clientHandle == IntPtr.Zero)
                {
                    return;
                }

                if (api.TryQueryRealtimeQuality(clientHandle, interfaceID, out var dataSize, out data))
                {
                    ApplyConnectionQuality(data, dataSize, snapshot);
                }
            }
            catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException)
            {
                // A Windows installation may lack the Native Wi-Fi library or a required export.
            }
            finally
            {
                if (data != IntPtr.Zero)
                {
                    api.Free(data);
                }

                if (clientHandle != IntPtr.Zero)
                {
                    api.Close(clientHandle);
                }
            }
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Represents the fixed header of WLAN_REALTIME_CONNECTION_QUALITY.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct WlanRealtimeConnectionQualityHeader
        {
            #region Fields

            /// <summary>
            /// Contains the association's DOT11_PHY_TYPE.
            /// </summary>
            public int PhysicalLayerType;

            /// <summary>
            /// Contains the connection quality as a percentage from 0 to 100.
            /// </summary>
            public uint LinkQuality;

            /// <summary>
            /// Contains the receive link rate in kilobits per second.
            /// </summary>
            public uint ReceiveRateKilobitsPerSecond;

            /// <summary>
            /// Contains the transmit link rate in kilobits per second.
            /// </summary>
            public uint TransmitRateKilobitsPerSecond;

            /// <summary>
            /// Contains the native BOOL indicating a multi-link connection.
            /// </summary>
            public int IsMultiLinkConnection;

            /// <summary>
            /// Contains the number of link entries following the header.
            /// </summary>
            public uint LinkCount;

            #endregion
        }

        #endregion
    }
}
