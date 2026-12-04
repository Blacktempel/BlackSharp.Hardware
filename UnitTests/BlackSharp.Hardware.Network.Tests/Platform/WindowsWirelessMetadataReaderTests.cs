// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Network.Models;
using BlackSharp.Hardware.Network.Platform;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Network.Tests.Platform
{
    /// <summary>
    /// Verifies the handling of Windows WLAN metadata with synthetic interfaces and response buffers.
    /// </summary>
    [TestClass]
    public sealed class WindowsWirelessMetadataReaderTests
    {
        #region Public

        /// <summary>
        /// Verifies decoding of signal quality, receive rate, and transmit rate.
        /// </summary>
        [TestMethod]
        public void AppliesRealtimeSignalQualityAndDirectionalRates()
        {
            // Arrange
            var snapshot = new NetworkInterfaceSnapshot { WirelessNetworkName = "Test network" };
            var data     = new byte[]
            {
                0x0B, 0x00, 0x00, 0x00, // PHY type
                0x59, 0x00, 0x00, 0x00, // 89 percent
                0x80, 0x4F, 0x12, 0x00, // 1,200,000 kbit/s receive
                0xF0, 0xAC, 0x0D, 0x00, // 896,240 kbit/s transmit
                0x00, 0x00, 0x00, 0x00, // Multi-link flag
                0x01, 0x00, 0x00, 0x00, // Link count
            };

            var buffer = Marshal.AllocHGlobal(data.Length);

            try
            {
                Marshal.Copy(data, 0, buffer, data.Length);

                // Act
                WindowsWirelessMetadataReader.ApplyConnectionQuality(buffer, (uint)data.Length, snapshot);

                // Assert
                Assert.AreEqual(89d           , snapshot.WirelessSignalQualityPercent  );
                Assert.AreEqual(1_200_000_000L, snapshot.ReceiveLinkSpeedBitsPerSecond );
                Assert.AreEqual(896_240_000L  , snapshot.TransmitLinkSpeedBitsPerSecond);
                Assert.AreEqual("Test network", snapshot.WirelessNetworkName           );
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        /// <summary>
        /// Verifies that empty and truncated responses preserve the snapshot's link information.
        /// </summary>
        [TestMethod]
        public void PreservesSnapshotWhenTheResponseIsMissingOrTruncated()
        {
            // Arrange
            var snapshot = new NetworkInterfaceSnapshot
            {
                ReceiveLinkSpeedBitsPerSecond  = 1_000_000L,
                TransmitLinkSpeedBitsPerSecond = 2_000_000L,
            };

            var buffer = Marshal.AllocHGlobal(1);

            try
            {
                // Act
                WindowsWirelessMetadataReader.ApplyConnectionQuality(IntPtr.Zero, 24, snapshot);
                WindowsWirelessMetadataReader.ApplyConnectionQuality(buffer     ,  1, snapshot);

                // Assert
                Assert.IsNull(snapshot.WirelessSignalQualityPercent);

                Assert.AreEqual(1_000_000L, snapshot.ReceiveLinkSpeedBitsPerSecond );
                Assert.AreEqual(2_000_000L, snapshot.TransmitLinkSpeedBitsPerSecond);
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        /// <summary>
        /// Verifies that zero rates preserve the existing link rates and excessive quality is clamped.
        /// </summary>
        [TestMethod]
        public void PreservesRatesWhenNativeRatesAreZeroAndClampsQuality()
        {
            // Arrange
            var snapshot = new NetworkInterfaceSnapshot
            {
                ReceiveLinkSpeedBitsPerSecond  = 1_000_000L,
                TransmitLinkSpeedBitsPerSecond = 2_000_000L,
            };

            var data   = new byte[24];
            data[4]    = 140;
            var buffer = Marshal.AllocHGlobal(data.Length);

            try
            {
                Marshal.Copy(data, 0, buffer, data.Length);

                // Act
                WindowsWirelessMetadataReader.ApplyConnectionQuality(buffer, (uint)data.Length, snapshot);

                // Assert
                Assert.AreEqual(100d      , snapshot.WirelessSignalQualityPercent  );
                Assert.AreEqual(1_000_000L, snapshot.ReceiveLinkSpeedBitsPerSecond );
                Assert.AreEqual(2_000_000L, snapshot.TransmitLinkSpeedBitsPerSecond);
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        /// <summary>
        /// Verifies snapshot enrichment and native-resource cleanup for usable or failed Windows quality queries.
        /// </summary>
        /// <param name="succeeded">Whether the quality API reports success.</param>
        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void EnrichmentFreesBothNativeResourcesWhenTheQualityQueryFinishes(bool succeeded)
        {
            // Arrange
            var id = Guid.NewGuid();
            var snapshot = new NetworkInterfaceSnapshot
            {
                ID                             = id.ToString(),
                InterfaceType                  = NetworkInterfaceType.Wireless80211,
                TransmitLinkSpeedBitsPerSecond = 3_000_000,
                ReceiveLinkSpeedBitsPerSecond  = 4_000_000,
            };

            using var api = new ScriptedQualityApi { QuerySucceeded = succeeded };

            // Act
            WindowsWirelessMetadataReader.Enrich(snapshot, api);

            // Assert
            Assert.AreEqual("Simulated WLAN", snapshot.WirelessNetworkName);
            Assert.AreEqual(id, api.RequestedID);
            Assert.AreEqual(succeeded ? 81D : (double?)null, snapshot.WirelessSignalQualityPercent);
            Assert.AreEqual(succeeded ? 25_000_000L : 4_000_000L, snapshot.ReceiveLinkSpeedBitsPerSecond);
            Assert.AreEqual(3_000_000L, snapshot.TransmitLinkSpeedBitsPerSecond);
            Assert.IsTrue(api.FreedReport);
            Assert.IsTrue(api.ClosedClient);
        }

        /// <summary>
        /// Verifies that an unavailable Native Wi-Fi library leaves the profile name usable.
        /// </summary>
        [TestMethod]
        public void ConnectionProfileNameSurvivesAnUnavailableQualityApi()
        {
            // Arrange
            using var api = new ScriptedQualityApi { FailToOpen = true };
            var snapshot = new NetworkInterfaceSnapshot
            {
                ID            = Guid.NewGuid().ToString(),
                InterfaceType = NetworkInterfaceType.Wireless80211,
            };

            // Act
            WindowsWirelessMetadataReader.Enrich(snapshot, api);

            // Assert
            Assert.AreEqual("Simulated WLAN", snapshot.WirelessNetworkName);
            Assert.IsFalse(api.ClosedClient);
            Assert.IsFalse(api.FreedReport);
            Assert.IsNull(snapshot.WirelessSignalQualityPercent);
        }

        /// <summary>
        /// Verifies early rejection of snapshots with no usable wireless adapter identifier.
        /// </summary>
        [TestMethod]
        public void NonWirelessOrInvalidAdaptersDoNotReachTheApi()
        {
            // Arrange
            var ethernet = new NetworkInterfaceSnapshot { ID = Guid.NewGuid().ToString(), InterfaceType = NetworkInterfaceType.Ethernet };
            var invalid  = new NetworkInterfaceSnapshot { ID = "not-an-id", InterfaceType = NetworkInterfaceType.Wireless80211 };

            // Act
            WindowsWirelessMetadataReader.Enrich(null, null);
            WindowsWirelessMetadataReader.Enrich(ethernet, null);
            WindowsWirelessMetadataReader.Enrich(invalid, null);

            // Assert
            Assert.IsNull(ethernet.WirelessSignalQualityPercent);
            Assert.IsNull(invalid.WirelessSignalQualityPercent);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Publishes a synthetic link header and records disposal of the requested native resources.
        /// </summary>
        private sealed class ScriptedQualityApi : IWindowsWirelessMetadataApi, IDisposable
        {
            #region Constructor

            /// <summary>
            /// Allocates the test report with only a receive rate present.
            /// </summary>
            public ScriptedQualityApi()
            {
                var report = new byte[24];
                BitConverter.GetBytes(81U).CopyTo(report, 4);
                BitConverter.GetBytes(25000U).CopyTo(report, 8);
                _report = Marshal.AllocHGlobal(report.Length);
                Marshal.Copy(report, 0, _report, report.Length);
            }

            #endregion

            #region Fields

            /// <summary>
            /// Contains the known synthetic header.
            /// </summary>
            private readonly IntPtr _report;

            #endregion

            #region Properties

            /// <summary>
            /// Gets or sets whether the query reports success.
            /// </summary>
            public bool QuerySucceeded { get; set; }

            /// <summary>
            /// Gets or sets whether opening the native client fails with an unavailable library.
            /// </summary>
            public bool FailToOpen { get; set; }

            /// <summary>
            /// Gets the adapter queried for realtime data.
            /// </summary>
            public Guid RequestedID { get; private set; }

            /// <summary>
            /// Gets whether the report was released by the reader.
            /// </summary>
            public bool FreedReport { get; private set; }

            /// <summary>
            /// Gets whether the client was closed by the reader.
            /// </summary>
            public bool ClosedClient { get; private set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public string ReadSSID(Guid interfaceID)
            {
                return "Simulated WLAN";
            }

            /// <inheritdoc/>
            public bool TryOpen(out IntPtr handle)
            {
                handle = IntPtr.Zero;
                if (FailToOpen)
                {
                    throw new DllNotFoundException();
                }

                handle = new IntPtr(1);

                return true;
            }

            /// <inheritdoc/>
            public bool TryQueryRealtimeQuality(IntPtr handle, Guid interfaceID, out uint size, out IntPtr data)
            {
                Assert.AreEqual(new IntPtr(1), handle);
                RequestedID = interfaceID;
                size        = 24;
                data        = _report;

                return QuerySucceeded;
            }

            /// <inheritdoc/>
            public void Free(IntPtr data)
            {
                Assert.AreEqual(_report, data);
                FreedReport = true;
            }

            /// <inheritdoc/>
            public void Close(IntPtr handle)
            {
                Assert.AreEqual(new IntPtr(1), handle);
                ClosedClient = true;
            }

            /// <inheritdoc/>
            public void Dispose()
            {
                Marshal.FreeHGlobal(_report);
            }

            #endregion
        }

        #endregion
    }
}
