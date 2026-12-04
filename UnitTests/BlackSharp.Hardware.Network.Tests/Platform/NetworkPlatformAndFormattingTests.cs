// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Network.Enumeration;
using BlackSharp.Hardware.Network.Models;
using BlackSharp.Hardware.Network.Monitoring;
using BlackSharp.Hardware.Network.Platform;
using BlackSharp.Hardware.Network.Provider;
using BlackSharp.Hardware.Network.Reporting;
using System.Net.NetworkInformation;

namespace BlackSharp.Hardware.Network.Tests.Platform
{
    /// <summary>
    /// Verifies platform metadata, value formatting, readings and change monitoring.
    /// </summary>
    [TestClass]
    public sealed class NetworkPlatformAndFormattingTests
    {
        #region Public

        /// <summary>
        /// Verifies that link speeds and byte counts use compact invariant units.
        /// </summary>
        [TestMethod]
        public void ValueFormatterFormatsSpeedsAndByteCounts()
        {
            // Act and assert
            Assert.AreEqual("Unavailable", NetworkValueFormatter.FormatLinkSpeed(null));
            Assert.AreEqual("Unavailable", NetworkValueFormatter.FormatLinkSpeed(0)   );

            Assert.IsFalse(string.IsNullOrWhiteSpace(NetworkValueFormatter.FormatLinkSpeed(null, true)));

            StringAssert.Contains(NetworkValueFormatter.FormatLinkSpeed(500), "kbit/s");
            StringAssert.Contains(NetworkValueFormatter.FormatLinkSpeed(2_000_000), "Mbit/s");
            StringAssert.Contains(NetworkValueFormatter.FormatLinkSpeed(3_000_000_000), "Gbit/s");

            StringAssert.Contains(NetworkValueFormatter.FormatBytes(12), "B");
            StringAssert.Contains(NetworkValueFormatter.FormatBytes(2_048), "kB");
            StringAssert.Contains(NetworkValueFormatter.FormatBytes(2 * 1_048_576), "MB");
            StringAssert.Contains(NetworkValueFormatter.FormatBytes(2L * 1_073_741_824), "GB");
        }

        /// <summary>
        /// Verifies byte, descriptor and unknown buffer size formatting.
        /// </summary>
        [TestMethod]
        public void ValueFormatterFormatsBufferSizes()
        {
            // Act and assert
            Assert.AreEqual("Unavailable", NetworkValueFormatter.FormatBufferSize(null, NetworkBufferSizeUnit.Bytes));
            Assert.AreEqual("Unavailable", NetworkValueFormatter.FormatBufferSize(-1, NetworkBufferSizeUnit.Bytes)  );

            Assert.IsFalse(string.IsNullOrWhiteSpace(NetworkValueFormatter.FormatBufferSize(null, NetworkBufferSizeUnit.Bytes, true)));

            StringAssert.Contains(NetworkValueFormatter.FormatBufferSize(1_024, NetworkBufferSizeUnit.Bytes), "kB");

            Assert.AreEqual("1 descriptor" , NetworkValueFormatter.FormatBufferSize(1, NetworkBufferSizeUnit.Descriptors));
            Assert.AreEqual("2 descriptors", NetworkValueFormatter.FormatBufferSize(2, NetworkBufferSizeUnit.Descriptors));
            Assert.AreEqual("7"            , NetworkValueFormatter.FormatBufferSize(7, NetworkBufferSizeUnit.Unknown)    );

            Assert.IsFalse(string.IsNullOrWhiteSpace(NetworkValueFormatter.FormatBufferSize(1, NetworkBufferSizeUnit.Descriptors, true)));
            Assert.IsFalse(string.IsNullOrWhiteSpace(NetworkValueFormatter.FormatBufferSize(2, NetworkBufferSizeUnit.Descriptors, true)));
        }

        /// <summary>
        /// Verifies invariant and localized interface type formatting for every framework value.
        /// </summary>
        [TestMethod]
        public void ValueFormatterFormatsEveryInterfaceType()
        {
            // Act and assert
            foreach (NetworkInterfaceType interfaceType in Enum.GetValues(typeof(NetworkInterfaceType)))
            {
                Assert.AreEqual(interfaceType.ToString(), NetworkValueFormatter.FormatInterfaceType(interfaceType));

                Assert.IsFalse(string.IsNullOrWhiteSpace(NetworkValueFormatter.FormatInterfaceType(interfaceType, true)));
            }

            Assert.IsFalse(string.IsNullOrWhiteSpace(NetworkValueFormatter.FormatInterfaceType((NetworkInterfaceType)(-1), true)));
        }

        /// <summary>
        /// Verifies invariant and localized operational status formatting for every framework value.
        /// </summary>
        [TestMethod]
        public void ValueFormatterFormatsEveryOperationalStatus()
        {
            // Act and assert
            foreach (OperationalStatus status in Enum.GetValues(typeof(OperationalStatus)))
            {
                Assert.AreEqual(status.ToString(), NetworkValueFormatter.FormatOperationalStatus(status));

                Assert.IsFalse(string.IsNullOrWhiteSpace(NetworkValueFormatter.FormatOperationalStatus(status, true)));
            }

            Assert.IsFalse(string.IsNullOrWhiteSpace(NetworkValueFormatter.FormatOperationalStatus((OperationalStatus)(-1), true)));
        }

        /// <summary>
        /// Verifies Linux interface name validation and property parsing with synthetic platform data.
        /// </summary>
        [TestMethod]
        public void LinuxMetadataReaderValidatesNamesAndParsesProperties()
        {
            // Act and assert
            Assert.IsTrue(LinuxNetworkAdapterMetadataReader.IsSafeInterfaceName("eth0"));
            Assert.IsFalse(LinuxNetworkAdapterMetadataReader.IsSafeInterfaceName(string.Empty));
            Assert.IsFalse(LinuxNetworkAdapterMetadataReader.IsSafeInterfaceName("."));
            Assert.IsFalse(LinuxNetworkAdapterMetadataReader.IsSafeInterfaceName(".."));
            Assert.IsFalse(LinuxNetworkAdapterMetadataReader.IsSafeInterfaceName("../eth0"));

            string path = Path.GetTempFileName();

            try
            {
                File.WriteAllLines(path, new[]
                {
                    "DRIVER=e1000e",
                    "INVALID",
                    "PCI_SLOT_NAME=0000:00:1f.6 ",
                    "=ignored",
                });

                var properties = LinuxNetworkAdapterMetadataReader.ReadProperties(path);

                Assert.AreEqual("e1000e"      , LinuxNetworkAdapterMetadataReader.GetValue(properties, "driver"       ));
                Assert.AreEqual("0000:00:1f.6", LinuxNetworkAdapterMetadataReader.GetValue(properties, "PCI_SLOT_NAME"));
                Assert.AreEqual(string.Empty  , LinuxNetworkAdapterMetadataReader.GetValue(properties, "missing"      ));
            }
            finally
            {
                File.Delete(path);
            }

            var missing = LinuxNetworkAdapterMetadataReader.ReadProperties(
                Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));

            Assert.AreEqual(0, missing.Count);
        }

        /// <summary>
        /// Verifies that Linux enrichment ignores unsafe or unavailable interfaces safely.
        /// </summary>
        [TestMethod]
        public void LinuxMetadataReaderHandlesUnavailableInterfaces()
        {
            // Arrange
            var unsafeSnapshot = NetworkTestData.CreateSnapshot();
            unsafeSnapshot.Name = "../invalid";

            var unavailableSnapshot = NetworkTestData.CreateSnapshot();
            var missingPath         = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

            // Act
            LinuxNetworkAdapterMetadataReader.Instance.Enrich(null);
            LinuxNetworkAdapterMetadataReader.Instance.Enrich(unsafeSnapshot);
            LinuxNetworkAdapterMetadataReader.ReadDeviceMetadata(unavailableSnapshot, missingPath);

            // Assert
            Assert.AreEqual(string.Empty, unavailableSnapshot.DriverName);
            Assert.AreEqual(string.Empty, unavailableSnapshot.VendorID  );
        }

        /// <summary>
        /// Verifies that Linux PCI details combine normalized IDs with the properties of the same device.
        /// </summary>
        [TestMethod]
        public void LinuxDeviceMetadataResolvesVendorAndDriver()
        {
            // Arrange
            var root     = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
            var snapshot = NetworkTestData.CreateSnapshot();

            try
            {
                File.WriteAllText(Path.Combine(root.FullName, "vendor"), "0x8086\n");
                File.WriteAllText(Path.Combine(root.FullName, "device"), "0x15f3\n");
                File.WriteAllText(Path.Combine(root.FullName, "subsystem_vendor"), "0x1043\n");
                File.WriteAllText(Path.Combine(root.FullName, "subsystem_device"), "0x87d2\n");
                File.WriteAllLines(Path.Combine(root.FullName, "uevent"), new[]
                {
                    "DRIVER=igc",
                    "PCI_SLOT_NAME=0000:05:00.0",
                    "MODALIAS=pci:v00008086d000015F3",
                });

                // Act
                LinuxNetworkAdapterMetadataReader.ReadDeviceMetadata(snapshot, root.FullName);

                // Assert
                Assert.AreEqual("Intel Corporation", snapshot.Manufacturer);
                Assert.AreEqual("0x8086", snapshot.VendorID);
                Assert.AreEqual("0x15F3", snapshot.DeviceID);
                Assert.AreEqual("0x1043", snapshot.SubsystemVendorID);
                Assert.AreEqual("0x87D2", snapshot.SubsystemDeviceID);
                Assert.AreEqual("igc", snapshot.DriverName);
                Assert.AreEqual("0000:05:00.0", snapshot.BusAddress);
                Assert.AreEqual("pci:v00008086d000015F3", snapshot.PnPDeviceID);
            }
            finally
            {
                root.Delete(true);
            }
        }

        /// <summary>
        /// Verifies that Linux metadata combines the configured device directory, signal statistics and association results.
        /// </summary>
        [TestMethod]
        public void LinuxWirelessEnrichmentMergesMetadataAndKeepsUnavailableLinkRates()
        {
            // Arrange
            var root = Path.Combine(Path.GetTempPath(), "BlackSharp-Network-" + Guid.NewGuid().ToString("N"));

            try
            {
                var device = Directory.CreateDirectory(Path.Combine(root, "test-wlan", "device"));
                var statistics = Path.Combine(root, "wireless");
                File.WriteAllText(Path.Combine(device.FullName, "vendor"), "0x8086");
                File.WriteAllText(Path.Combine(device.FullName, "uevent"), "DRIVER=test-net\nPCI_SLOT_NAME=0000:02:00.1");
                File.WriteAllText(statistics, "test-wlan: 0000 35. -40.");

                var source = new ScriptedWirelessLinkReader();
                var reader = new LinuxNetworkAdapterMetadataReader(root, statistics, source);
                var snapshot = new NetworkInterfaceSnapshot
                {
                    Name                           = "test-wlan",
                    InterfaceType                  = NetworkInterfaceType.Ethernet,
                    ReceiveLinkSpeedBitsPerSecond  = 2_000_000,
                    TransmitLinkSpeedBitsPerSecond = 3_000_000,
                };

                // Act
                reader.Enrich(snapshot);

                // Assert
                Assert.AreEqual(NetworkInterfaceType.Wireless80211, snapshot.InterfaceType);
                Assert.AreEqual("Test association", snapshot.WirelessNetworkName);
                Assert.AreEqual(50D, snapshot.WirelessSignalQualityPercent);
                Assert.AreEqual(1_000_000L, snapshot.ReceiveLinkSpeedBitsPerSecond);
                Assert.AreEqual(3_000_000L, snapshot.TransmitLinkSpeedBitsPerSecond);
                Assert.AreEqual("test-net", snapshot.DriverName);
                Assert.AreEqual("0000:02:00.1", snapshot.BusAddress);
                Assert.AreEqual("test-wlan", source.RequestedInterface);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        /// <summary>
        /// Verifies that a Linux wireless PHY identifies an adapter even when association and statistics are unavailable.
        /// </summary>
        [TestMethod]
        public void LinuxWirelessPhyRemainsClassifiedWhenWirelessSourcesFail()
        {
            // Arrange
            var root = Path.Combine(Path.GetTempPath(), "BlackSharp-Network-" + Guid.NewGuid().ToString("N"));

            try
            {
                Directory.CreateDirectory(Path.Combine(root, "test-phy", "phy80211"));

                var source = new ScriptedWirelessLinkReader { Unavailable = true };
                var reader = new LinuxNetworkAdapterMetadataReader(root, Path.Combine(root, "missing-statistics"), source);
                var snapshot = new NetworkInterfaceSnapshot
                {
                    Name                          = "test-phy",
                    ReceiveLinkSpeedBitsPerSecond = 4_000_000,
                };

                // Act
                reader.Enrich(snapshot);
                var invalidName = reader.ReadWirelessLink("../test-phy");

                // Assert
                Assert.AreEqual(NetworkInterfaceType.Wireless80211, snapshot.InterfaceType);
                Assert.AreEqual("test-phy", source.RequestedInterface);
                Assert.AreEqual(string.Empty, snapshot.WirelessNetworkName);
                Assert.IsNull(snapshot.WirelessSignalQualityPercent);
                Assert.AreEqual(4_000_000L, snapshot.ReceiveLinkSpeedBitsPerSecond);
                Assert.AreEqual(string.Empty, invalidName.NetworkName);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        /// <summary>
        /// Verifies that Linux signal quality comes from the selected interface and is normalized to a percentage.
        /// </summary>
        /// <param name="interfaceName">The interface whose quality should be read.</param>
        /// <param name="expectedQuality">The expected percentage, or no value for malformed or missing entries.</param>
        [TestMethod]
        [DataRow("wlan0", 50D)]
        [DataRow("wlan1", 100D)]
        [DataRow("wlan2", 0D)]
        [DataRow("wlan3", null)]
        [DataRow("wlan4", null)]
        [DataRow("missing", null)]
        public void LinuxWirelessStatisticsUseOnlyTheSelectedInterface(string interfaceName, double? expectedQuality)
        {
            // Arrange
            var lines = new[]
            {
                "Inter-| sta-|   Quality",
                " wlan0: 0000   35.  -40.",
                " wlan1: 0000   90.  -25.",
                " wlan2: 0000   -1.  -90.",
                " wlan3: 0000   invalid",
                " wlan4: 0000",
            };

            // Act
            var quality = LinuxNetworkAdapterMetadataReader.ParseWirelessSignalQuality(lines, interfaceName);

            // Assert
            Assert.AreEqual(expectedQuality, quality);
        }

        /// <summary>
        /// Verifies that nl80211 association attributes supply the SSID. Station attributes supply the negotiated rates.
        /// </summary>
        [TestMethod]
        public void LinuxWirelessLinkParsesNegotiatedRates()
        {
            // Arrange
            var link = new LinuxWirelessLinkInfo();

            byte[] accessPoint = { 0, 17, 34, 51, 68, 85 };

            var name = System.Text.Encoding.UTF8.GetBytes("Example Network");
            var informationElements = new byte[name.Length + 2];

            informationElements[1] = (byte)name.Length;
            Array.Copy(name, 0, informationElements, 2, name.Length);

            var bss = CreateNetlinkMessage(CreateNetlinkAttribute(47,
                CreateNetlinkAttribute(1, accessPoint),
                CreateNetlinkAttribute(6, informationElements),
                CreateNetlinkAttribute(9, BitConverter.GetBytes(1u))));

            var station = CreateNetlinkMessage(
                CreateNetlinkAttribute(6, accessPoint),
                CreateNetlinkAttribute(21,
                    CreateNetlinkAttribute(14, CreateNetlinkAttribute(5, BitConverter.GetBytes(9608u))),
                    CreateNetlinkAttribute(8, CreateNetlinkAttribute(5, BitConverter.GetBytes(12000u)))));

            // Act
            bool associated = LinuxNl80211Client.TryParseAssociatedBSS(bss, link, out byte[] associatedAddress);
            bool ratesRead  = LinuxNl80211Client.TryParseStation(station, associatedAddress, link);

            // Assert
            Assert.IsTrue(associated);
            Assert.IsTrue(ratesRead);

            Assert.AreEqual("Example Network", link.NetworkName);
            Assert.AreEqual(960800000L, link.ReceiveRateBitsPerSecond);
            Assert.AreEqual(1200000000L, link.TransmitRateBitsPerSecond);

            Assert.IsNull(link.SignalQualityPercent);
        }

        /// <summary>
        /// Verifies link-rate validation for disconnected BSS entries and malformed station data.
        /// </summary>
        [TestMethod]
        public void LinuxWirelessLinkRejectsUnassociatedAndInvalidMessages()
        {
            // Arrange
            var link = new LinuxWirelessLinkInfo();

            byte[] accessPoint = { 0, 17, 34, 51, 68, 85 };

            var unassociated = CreateNetlinkMessage(CreateNetlinkAttribute(47,
                CreateNetlinkAttribute(1, accessPoint),
                CreateNetlinkAttribute(9, BitConverter.GetBytes(0u))));

            var invalid = CreateNetlinkMessage(CreateNetlinkAttribute(47, new byte[] { 2, 0, 1, 0 }));

            // Act and assert
            Assert.IsFalse(LinuxNl80211Client.TryParseAssociatedBSS(unassociated, link, out _));
            Assert.IsFalse(LinuxNl80211Client.TryParseAssociatedBSS(invalid, link, out _));
            Assert.IsFalse(LinuxNl80211Client.TryParseStation(invalid, accessPoint, link));

            Assert.IsNull(link.ReceiveRateBitsPerSecond);
            Assert.IsNull(link.TransmitRateBitsPerSecond);
        }

        /// <summary>
        /// Verifies that older drivers using 16-bit bitrate attributes are supported as well.
        /// </summary>
        [TestMethod]
        public void LinuxWirelessLinkParsesLegacyRateAttributes()
        {
            // Arrange
            var link = new LinuxWirelessLinkInfo();

            byte[] accessPoint = { 0, 17, 34, 51, 68, 85 };

            var station = CreateNetlinkMessage(
                CreateNetlinkAttribute(6, accessPoint),
                CreateNetlinkAttribute(21,
                    CreateNetlinkAttribute(14, CreateNetlinkAttribute(1, BitConverter.GetBytes((ushort)540))),
                    CreateNetlinkAttribute(8, CreateNetlinkAttribute(1, BitConverter.GetBytes((ushort)110)))));

            // Act
            bool ratesRead = LinuxNl80211Client.TryParseStation(station, accessPoint, link);

            // Assert
            Assert.IsTrue(ratesRead);

            Assert.AreEqual(54000000L, link.ReceiveRateBitsPerSecond);
            Assert.AreEqual(11000000L, link.TransmitRateBitsPerSecond);
        }

        /// <summary>
        /// Verifies that association remains usable when the scan cache lacks a readable SSID.
        /// </summary>
        /// <param name="includeTruncatedSSID">Whether to include an incomplete SSID information element.</param>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void LinuxWirelessAssociationKeepsAccessPointWithNoReadableSSID(bool includeTruncatedSSID)
        {
            // Arrange
            byte[] accessPoint = { 0, 17, 34, 51, 68, 85 };
            var link = new LinuxWirelessLinkInfo { SignalQualityPercent = 55D };
            var elements = includeTruncatedSSID
                ? CreateNetlinkAttribute(6, new byte[] { 221, 1, 32, 0, 5, 65, 66 })
                : Array.Empty<byte>();

            var bss = CreateNetlinkMessage(CreateNetlinkAttribute(47,
                CreateNetlinkAttribute(1, accessPoint),
                elements,
                CreateNetlinkAttribute(9, BitConverter.GetBytes(2U))));

            // Act
            var associated = LinuxNl80211Client.TryParseAssociatedBSS(bss, link, out var associatedAddress);

            // Assert
            Assert.IsTrue(associated);
            CollectionAssert.AreEqual(accessPoint, associatedAddress);
            Assert.AreEqual(string.Empty, link.NetworkName);
            Assert.AreEqual(55D, link.SignalQualityPercent);
        }

        /// <summary>
        /// Verifies that a report claiming association still needs a complete access point address.
        /// </summary>
        [TestMethod]
        public void LinuxWirelessAssociationRejectsTruncatedAccessPointAddress()
        {
            // Arrange
            var link = new LinuxWirelessLinkInfo();
            var bss  = CreateNetlinkMessage(CreateNetlinkAttribute(47,
                CreateNetlinkAttribute(1, new byte[] { 0, 17, 34, 51, 68 }),
                CreateNetlinkAttribute(9, BitConverter.GetBytes(1U))));

            // Act
            var associated = LinuxNl80211Client.TryParseAssociatedBSS(bss, link, out var associatedAddress);

            // Assert
            Assert.IsFalse(associated);
            Assert.IsNull(associatedAddress);
        }

        /// <summary>
        /// Verifies that a station reply for another access point cannot update the current link.
        /// </summary>
        [TestMethod]
        public void LinuxWirelessStationRejectsRatesFromDifferentAccessPoint()
        {
            // Arrange
            var link = new LinuxWirelessLinkInfo { NetworkName = "Current network" };
            byte[] accessPoint = { 0, 17, 34, 51, 68, 85 };
            byte[] otherPoint  = { 0, 17, 34, 51, 68, 86 };

            var station = CreateNetlinkMessage(
                CreateNetlinkAttribute(6, otherPoint),
                CreateNetlinkAttribute(21,
                    CreateNetlinkAttribute(14, CreateNetlinkAttribute(5, BitConverter.GetBytes(9608U)))));

            // Act
            var matchesAccessPoint = LinuxNl80211Client.TryParseStation(station, accessPoint, link);

            // Assert
            Assert.IsFalse(matchesAccessPoint);
            Assert.AreEqual("Current network", link.NetworkName);
            Assert.IsNull(link.ReceiveRateBitsPerSecond);
            Assert.IsNull(link.TransmitRateBitsPerSecond);
        }

        /// <summary>
        /// Verifies fallback to a valid legacy RX rate. An invalid TX rate remains unset.
        /// </summary>
        [TestMethod]
        public void LinuxWirelessStationPreservesUsableDirectionWhenRateAttributesAreIncomplete()
        {
            // Arrange
            var link = new LinuxWirelessLinkInfo();
            byte[] accessPoint = { 0, 17, 34, 51, 68, 85 };

            var station = CreateNetlinkMessage(
                CreateNetlinkAttribute(6, accessPoint),
                CreateNetlinkAttribute(21,
                    CreateNetlinkAttribute(0x8000 | 14,
                        CreateNetlinkAttribute(5, new byte[] { 1, 2 }),
                        CreateNetlinkAttribute(1, BitConverter.GetBytes((ushort)540))),
                    CreateNetlinkAttribute(0x8000 | 8,
                        CreateNetlinkAttribute(1, new byte[] { 0x83 }))));

            // Act
            var matchesAccessPoint = LinuxNl80211Client.TryParseStation(station, accessPoint, link);

            // Assert
            Assert.IsTrue(matchesAccessPoint);
            Assert.AreEqual(54_000_000L, link.ReceiveRateBitsPerSecond);
            Assert.IsNull(link.TransmitRateBitsPerSecond);
        }

        /// <summary>
        /// Verifies that only the requested kernel reply is added to a completed multipart response.
        /// </summary>
        [TestMethod]
        public void NetlinkCollectorSkipsRepliesFromOtherRequestsAndSenders()
        {
            // Arrange
            const uint sequence = 37;
            const ushort family = 81;

            var matching = CreateNetlinkReply(family, 0, sequence, 0, new byte[] { 1, 0, 0, 0 });
            var datagram = CreateNetlinkReply(family, 0, sequence - 1, 0, new byte[] { 2, 0, 0, 0 })
                .Concat(CreateNetlinkReply(family, 0, sequence, 24, new byte[] { 3, 0, 0, 0 }))
                .Concat(CreateNetlinkReply(2, 0, sequence, 0, BitConverter.GetBytes(0)))
                .Concat(matching)
                .Concat(CreateNetlinkReply(3, 0, sequence, 0, Array.Empty<byte>()))
                .ToArray();

            var replies = new List<byte[]>();

            // Act
            var valid = LinuxNl80211Client.TryCollectReplies(datagram, datagram.Length, sequence, family, replies, out var finished);

            // Assert
            Assert.IsTrue(valid);
            Assert.IsTrue(finished);
            CollectionAssert.AreEqual(matching, replies.Single());
        }

        /// <summary>
        /// Verifies rejection of interrupted dumps, kernel errors and truncated messages.
        /// </summary>
        [TestMethod]
        public void NetlinkCollectorRejectsInterruptedDumpsAndErrors()
        {
            // Arrange
            const uint sequence = 37;
            const ushort family = 81;

            var interrupted = CreateNetlinkReply(3, 0x10, sequence, 0, Array.Empty<byte>());
            var error       = CreateNetlinkReply(2, 0, sequence, 0, BitConverter.GetBytes(-1));
            var truncated   = CreateNetlinkReply(family, 0, sequence, 0, new byte[4]);
            var replies     = new List<byte[]>();

            // Act
            var dumpAccepted       = LinuxNl80211Client.TryCollectReplies(interrupted, interrupted.Length, sequence, family, replies, out var dumpFinished);
            var errorAccepted      = LinuxNl80211Client.TryCollectReplies(error, error.Length, sequence, family, replies, out var errorFinished);
            var truncatedAccepted = LinuxNl80211Client.TryCollectReplies(truncated, truncated.Length - 1, sequence, family, replies, out var truncatedFinished);

            // Assert
            Assert.IsFalse(dumpAccepted);
            Assert.IsFalse(errorAccepted);
            Assert.IsFalse(truncatedAccepted);
            Assert.IsFalse(dumpFinished);
            Assert.IsFalse(errorFinished);
            Assert.IsFalse(truncatedFinished);
            Assert.IsEmpty(replies);
        }

        /// <summary>
        /// Verifies that the generic-netlink family lookup names nl80211 in a NUL-terminated attribute.
        /// </summary>
        [TestMethod]
        public void NetlinkFamilyRequestNamesTheControlFamilyAndLookupTarget()
        {
            // Act
            var request = LinuxNl80211Client.BuildFamilyRequest();

            // Assert
            Assert.AreEqual(32, request.Length);
            Assert.AreEqual((uint)request.Length, BitConverter.ToUInt32(request, 0));
            Assert.AreEqual((ushort)16, BitConverter.ToUInt16(request, 4));
            Assert.AreEqual((ushort)5, BitConverter.ToUInt16(request, 6));
            Assert.AreEqual(1U, BitConverter.ToUInt32(request, 8));
            Assert.AreEqual(0U, BitConverter.ToUInt32(request, 12));
            Assert.AreEqual((byte)3, request[16]);
            Assert.AreEqual((byte)1, request[17]);
            Assert.AreEqual((ushort)12, BitConverter.ToUInt16(request, 20));
            Assert.AreEqual((ushort)2, BitConverter.ToUInt16(request, 22));
            Assert.AreEqual("nl80211\0", System.Text.Encoding.ASCII.GetString(request, 24, 8));
        }

        /// <summary>
        /// Verifies that a truncated family attribute is ignored and a valid identifier survives reply filtering.
        /// </summary>
        [TestMethod]
        public void NetlinkFamilyLookupFindsCompleteIdentifierAfterShortReply()
        {
            // Arrange
            var truncated = CreateNetlinkMessage(CreateNetlinkAttribute(1, new byte[] { 88 }));
            var valid     = CreateNetlinkMessage(CreateNetlinkAttribute(1, BitConverter.GetBytes((ushort)223)));
            var zero      = CreateNetlinkMessage(CreateNetlinkAttribute(1, BitConverter.GetBytes((ushort)0)));

            // Act
            var found      = LinuxNl80211Client.TryReadFamilyID(new[] { truncated, valid }, out var familyID);
            var foundZero  = LinuxNl80211Client.TryReadFamilyID(new[] { zero }, out _);
            var foundShort = LinuxNl80211Client.TryReadFamilyID(new[] { truncated }, out var incompleteID);

            // Assert
            Assert.IsTrue(found);
            Assert.AreEqual((ushort)223, familyID);
            Assert.IsFalse(foundZero);
            Assert.IsFalse(foundShort);
            Assert.AreEqual((ushort)0, incompleteID);
        }

        /// <summary>
        /// Verifies that scan and station requests carry the interface index. The station address is optional.
        /// </summary>
        /// <param name="includeStation">Whether to include the station address in the request.</param>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void WirelessNetlinkRequestEncodesInterfaceAndOptionalStationAddress(bool includeStation)
        {
            // Arrange
            const ushort familyID       = 223;
            const uint   sequence       = 291;
            const uint   interfaceIndex = 1042;

            byte[] station = includeStation ? new byte[] { 0, 17, 34, 51, 68, 85 } : null;
            byte   command = includeStation ? (byte)17 : (byte)32;
            ushort flags   = includeStation ? (ushort)1 : (ushort)0x301;

            // Act
            var request = LinuxNl80211Client.BuildWirelessRequest(familyID, command, flags, sequence, interfaceIndex, station);

            // Assert
            Assert.AreEqual(includeStation ? 40 : 28, request.Length);
            Assert.AreEqual((uint)request.Length, BitConverter.ToUInt32(request, 0));
            Assert.AreEqual(familyID, BitConverter.ToUInt16(request, 4));
            Assert.AreEqual(flags, BitConverter.ToUInt16(request, 6));
            Assert.AreEqual(sequence, BitConverter.ToUInt32(request, 8));
            Assert.AreEqual(command, request[16]);
            Assert.AreEqual((ushort)8, BitConverter.ToUInt16(request, 20));
            Assert.AreEqual((ushort)3, BitConverter.ToUInt16(request, 22));
            Assert.AreEqual(interfaceIndex, BitConverter.ToUInt32(request, 24));

            if (includeStation)
            {
                Assert.AreEqual((ushort)10, BitConverter.ToUInt16(request, 28));
                Assert.AreEqual((ushort)6, BitConverter.ToUInt16(request, 30));
                CollectionAssert.AreEqual(station, request.Skip(32).Take(6).ToArray());
                CollectionAssert.AreEqual(new byte[2], request.Skip(38).ToArray());
            }
        }

        /// <summary>
        /// Verifies that scan cache responses are consumed through their terminator before querying the linked station.
        /// </summary>
        [TestMethod]
        public void WirelessLinkQueryUsesOnlyTheAssociatedAccessPoint()
        {
            // Arrange
            const ushort familyID       = 57;
            const uint   interfaceIndex = 12;

            byte[] associatedAddress = { 0, 1, 2, 3, 4, 5 };
            byte[] otherAddress      = { 0, 1, 2, 3, 4, 6 };

            var family = CreateNetlinkWirelessReply(16, 1, CreateNetlinkAttribute(1, BitConverter.GetBytes(familyID)));
            var other = CreateNetlinkWirelessReply(familyID, 2, CreateNetlinkAttribute(47,
                CreateNetlinkAttribute(1, otherAddress),
                CreateNetlinkAttribute(9, BitConverter.GetBytes(0U))));
            var associated = CreateNetlinkWirelessReply(familyID, 2, CreateNetlinkAttribute(47,
                CreateNetlinkAttribute(1, associatedAddress),
                CreateNetlinkAttribute(6, new byte[] { 0, 4, (byte)'T', (byte)'e', (byte)'s', (byte)'t' }),
                CreateNetlinkAttribute(9, BitConverter.GetBytes(1U))));
            var station = CreateNetlinkWirelessReply(familyID, 3,
                CreateNetlinkAttribute(6, associatedAddress),
                CreateNetlinkAttribute(21,
                    CreateNetlinkAttribute(8, CreateNetlinkAttribute(5, BitConverter.GetBytes(2400U)))));

            using var socket = new ScriptedNetlinkSocket(
                family,
                other,
                associated,
                CreateNetlinkReply(3, 0, 2, 0, Array.Empty<byte>()),
                station);

            var link = new LinuxWirelessLinkInfo { SignalQualityPercent = 50D };

            // Act
            LinuxNl80211Client.ReadWirelessLink(socket, interfaceIndex, link);

            // Assert
            Assert.AreEqual("Test", link.NetworkName);
            Assert.AreEqual(50D, link.SignalQualityPercent);
            Assert.AreEqual(240_000_000L, link.TransmitRateBitsPerSecond);
            Assert.IsNull(link.ReceiveRateBitsPerSecond);
            Assert.HasCount(3, socket.Requests);
            Assert.AreEqual(0, socket.RemainingDatagrams);

            CollectionAssert.AreEqual(new byte[] { 3, 32, 17 }, socket.Requests.Select(request => request[16]).ToArray());
            CollectionAssert.AreEqual(associatedAddress, socket.Requests[2].Skip(32).Take(6).ToArray());
        }

        /// <summary>
        /// Verifies that a failed bind-independent query never fabricates association state or runs a station request.
        /// </summary>
        /// <param name="failureStage">The simulated failure stage in request order.</param>
        [TestMethod]
        [DataRow(0)]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        public void WirelessLinkQueryRetainsSignalWhenAssociationIsUnavailable(int failureStage)
        {
            // Arrange
            const ushort familyID = 57;

            var family = CreateNetlinkWirelessReply(16, 1, CreateNetlinkAttribute(1, BitConverter.GetBytes(familyID)));
            var datagrams = failureStage switch
            {
                0 or 1 => Array.Empty<byte[]>(),
                2      => new[] { family, CreateNetlinkReply(3, 0x10, 2, 0, Array.Empty<byte>()) },
                _      => new[] { family, CreateNetlinkReply(3, 0, 2, 0, Array.Empty<byte>()) },
            };

            using var socket = new ScriptedNetlinkSocket(datagrams) { CanSend = failureStage != 0 };
            var link = new LinuxWirelessLinkInfo { SignalQualityPercent = 42D };

            // Act
            LinuxNl80211Client.ReadWirelessLink(socket, 12, link);

            // Assert
            Assert.AreEqual(failureStage < 2 ? 1 : 2, socket.Requests.Count);
            Assert.AreEqual(42D, link.SignalQualityPercent);
            Assert.AreEqual(string.Empty, link.NetworkName);
            Assert.IsNull(link.ReceiveRateBitsPerSecond);
            Assert.IsNull(link.TransmitRateBitsPerSecond);
        }

        /// <summary>
        /// Verifies that readings can be copied, cloned and applied only to their own interface.
        /// </summary>
        [TestMethod]
        public void InterfaceReadingCopiesAndAppliesAllValues()
        {
            // Arrange
            var snapshot = NetworkTestData.CreateSnapshot();
            var reading  = NetworkInterfaceReading.FromSnapshot(snapshot);
            var clone    = reading.Clone();

            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => NetworkInterfaceReading.FromSnapshot(null));
            Assert.ThrowsExactly<ArgumentNullException>(() => reading.ApplyTo(null));

            var differentSnapshot = NetworkTestData.CreateSnapshot("different", "Different");

            Assert.ThrowsExactly<ArgumentException>(() => reading.ApplyTo(differentSnapshot));

            clone.OperationalStatus              = OperationalStatus.Down;
            clone.ReceiveLinkSpeedBitsPerSecond  = 100;
            clone.TransmitLinkSpeedBitsPerSecond = 200;
            clone.WirelessNetworkName            = null;
            clone.WirelessSignalQualityPercent   = 25;
            clone.BytesReceived                  = 1;
            clone.BytesSent                      = 2;
            clone.UnicastPacketsReceived         = 3;
            clone.UnicastPacketsSent             = 4;
            clone.NonUnicastPacketsReceived      = 5;
            clone.NonUnicastPacketsSent          = 6;
            clone.IncomingPacketsDiscarded       = 7;
            clone.OutgoingPacketsDiscarded       = 8;
            clone.IncomingPacketsWithErrors      = 9;
            clone.OutgoingPacketsWithErrors      = 10;
            clone.IncomingUnknownProtocolPackets = 11;
            clone.OutputQueueLength              = 12;
            clone.Timestamp                      = 13;
            clone.TimestampFrequency             = 14;

            clone.ApplyTo(snapshot);

            Assert.AreEqual(OperationalStatus.Down, snapshot.OperationalStatus             );
            Assert.AreEqual(100                   , snapshot.ReceiveLinkSpeedBitsPerSecond );
            Assert.AreEqual(200                   , snapshot.TransmitLinkSpeedBitsPerSecond);
            Assert.AreEqual(string.Empty          , snapshot.WirelessNetworkName           );
            Assert.AreEqual(25                    , snapshot.WirelessSignalQualityPercent  );
            Assert.AreEqual(1                     , snapshot.BytesReceived                 );
            Assert.AreEqual(2                     , snapshot.BytesSent                     );
            Assert.AreEqual(3                     , snapshot.UnicastPacketsReceived        );
            Assert.AreEqual(4                     , snapshot.UnicastPacketsSent            );
            Assert.AreEqual(5                     , snapshot.NonUnicastPacketsReceived     );
            Assert.AreEqual(6                     , snapshot.NonUnicastPacketsSent         );
            Assert.AreEqual(7                     , snapshot.IncomingPacketsDiscarded      );
            Assert.AreEqual(8                     , snapshot.OutgoingPacketsDiscarded      );
            Assert.AreEqual(9                     , snapshot.IncomingPacketsWithErrors     );
            Assert.AreEqual(10                    , snapshot.OutgoingPacketsWithErrors     );
            Assert.AreEqual(11                    , snapshot.IncomingUnknownProtocolPackets);
            Assert.AreEqual(12                    , snapshot.OutputQueueLength             );
            Assert.AreEqual(13                    , snapshot.Timestamp                     );
            Assert.AreEqual(14                    , snapshot.TimestampFrequency            );
        }

        /// <summary>
        /// Verifies that the system monitor forwards change notifications and can be disposed repeatedly.
        /// </summary>
        [TestMethod]
        public void SystemNetworkChangeMonitorRaisesAndDisposesSafely()
        {
            // Arrange
            using var monitor = new SystemNetworkChangeMonitor(false);
            int changeCount   = 0;

            monitor.NetworkChanged += (_, _) => ++changeCount;

            // Act
            monitor.OnNetworkAddressChanged(null, EventArgs.Empty);
            monitor.RaiseNetworkChanged();

            // Assert
            Assert.AreEqual(2, changeCount);

            monitor.Dispose();
            monitor.Dispose();
        }

        /// <summary>
        /// Verifies enumerator rejection paths and pure private helpers used around unstable adapters.
        /// </summary>
        [TestMethod]
        public void SystemEnumeratorHandlesInvalidInputsAndHelperFailures()
        {
            // Arrange
            var enumerator = new SystemNetworkInterfaceEnumerator();

            // Act and assert
            Assert.AreEqual(0, enumerator.GetNetworkInterfaceReadings(null).Count);

            Assert.IsFalse(enumerator.TryGetNetworkInterface(null, out var snapshot));
            Assert.IsNull(snapshot);

            Assert.IsFalse(enumerator.TryGetNetworkInterfaceReading(string.Empty, out var reading));
            Assert.IsNull(reading);

            var options = new NetworkInterfaceEnumerationOptions
            {
                IncludeInactiveInterfaces       = false,
                IncludeLoopbackInterfaces       = false,
                IncludeTunnelInterfaces         = false,
                IncludeVirtualInterfaces        = false,
                IncludeHiddenOrFilterInterfaces = false,
            };

            var candidate = NetworkTestData.CreateSnapshot();

            candidate.InterfaceType = NetworkInterfaceType.Loopback;

            Assert.IsFalse(SystemNetworkInterfaceEnumerator.ShouldInclude(candidate, options));

            candidate.InterfaceType = NetworkInterfaceType.Tunnel;

            Assert.IsFalse(SystemNetworkInterfaceEnumerator.ShouldInclude(candidate, options));

            candidate.InterfaceType = NetworkInterfaceType.Ethernet;
            candidate.IsVirtual     = true;

            Assert.IsFalse(SystemNetworkInterfaceEnumerator.ShouldInclude(candidate, options));

            candidate.IsVirtual                 = false;
            candidate.IsHiddenOrFilterInterface = true;

            Assert.IsFalse(SystemNetworkInterfaceEnumerator.ShouldInclude(candidate, options));

            candidate.IsHiddenOrFilterInterface = false;
            candidate.OperationalStatus         = OperationalStatus.Down;

            Assert.IsFalse(SystemNetworkInterfaceEnumerator.ShouldInclude(candidate, options));

            options.IncludeInactiveInterfaces = true;

            Assert.IsTrue(SystemNetworkInterfaceEnumerator.ShouldInclude(candidate, options));

            Func<IEnumerable<string>> throwingRead = () => throw new InvalidOperationException();
            var addresses                          = SystemNetworkInterfaceEnumerator.ReadAddresses(throwingRead);

            Assert.AreEqual(0 , addresses.Count                                    );
            Assert.AreEqual(0L, SystemNetworkInterfaceEnumerator.NonNegative(-1L));
            Assert.AreEqual(7L, SystemNetworkInterfaceEnumerator.NonNegative(7L) );
        }

        /// <summary>
        /// Verifies provider construction, interface dispatch, refresh failures and repeated disposal.
        /// </summary>
        [TestMethod]
        public void ProviderHandlesPublicAndFailurePaths()
        {
            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(
                () => new NetworkHardwareProvider((INetworkInterfaceEnumerator)null));

            var unusedMonitor = new FakeNetworkChangeMonitor();

            using (var provider = new NetworkHardwareProvider(
                new FakeNetworkInterfaceEnumerator(),
                unusedMonitor,
                new NetworkHardwareProviderOptions { EnableHardwareChangeMonitoring = false }))
            {
                Assert.IsTrue(unusedMonitor.IsDisposed);

                Assert.AreEqual(0, provider.DiscoverHardware().Count);

                provider.RefreshHardware(null);
            }

            var enumerator = new FakeNetworkInterfaceEnumerator();

            enumerator.SetSnapshots(NetworkTestData.CreateSnapshot());

            var testedProvider = new NetworkHardwareProvider(enumerator, NetworkTestData.CreateOptions());
            var hardware       = testedProvider.DiscoverNetworkHardware().Single();

            enumerator.ThrowOnRead = true;
            testedProvider.RefreshNetworkHardware(new NetworkHardware[] { null, hardware });

            Assert.IsFalse(hardware.LastRefreshSucceeded);

            testedProvider.Dispose();
            testedProvider.Dispose();

        }

        /// <summary>
        /// Verifies direct hardware validation and failed single-reading refreshes.
        /// </summary>
        [TestMethod]
        public void NetworkHardwareValidatesSnapshotsAndReadings()
        {
            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(
                () => new NetworkHardware(null, null, new SensorLifecycleOptions()));

            var invalidSnapshot = NetworkTestData.CreateSnapshot();

            invalidSnapshot.ID = " ";

            Assert.ThrowsExactly<ArgumentException>(
                () => new NetworkHardware(invalidSnapshot, null, new SensorLifecycleOptions()));

            var snapshot = NetworkTestData.CreateSnapshot();
            var hardware = new NetworkHardware(snapshot, _ => null, new SensorLifecycleOptions());

            hardware.Refresh();

            Assert.IsFalse(hardware.LastRefreshSucceeded);

            Assert.ThrowsExactly<ArgumentNullException>(() => hardware.ApplyReading(null));
            Assert.ThrowsExactly<ArgumentNullException>(() => hardware.ApplySnapshot(null));

            var wrongReading = NetworkInterfaceReading.FromSnapshot(snapshot);

            wrongReading.ID = "different";

            Assert.ThrowsExactly<ArgumentException>(() => hardware.ApplyReading(wrongReading));

            var wrongSnapshot = snapshot.Clone();

            wrongSnapshot.ID = "different";

            Assert.ThrowsExactly<ArgumentException>(() => hardware.ApplySnapshot(wrongSnapshot));

            var throwingHardware = new NetworkHardware(
                snapshot,
                _ => throw new InvalidOperationException(),
                new SensorLifecycleOptions());

            throwingHardware.Refresh();

            Assert.IsFalse(throwingHardware.LastRefreshSucceeded);
        }

        #endregion

        #region Private

        /// <summary>
        /// Builds an aligned netlink attribute for protocol-parser tests.
        /// </summary>
        private static byte[] CreateNetlinkAttribute(ushort type, params byte[][] values)
        {
            int payloadLength = values.Sum(value => value.Length);
            int recordLength  = 4 + payloadLength;
            var attribute     = new byte[(recordLength + 3) & ~3];

            BitConverter.GetBytes((ushort)recordLength).CopyTo(attribute, 0);
            BitConverter.GetBytes(type).CopyTo(attribute, 2);

            int offset = 4;

            foreach (var value in values)
            {
                Array.Copy(value, 0, attribute, offset, value.Length);
                offset += value.Length;
            }

            return attribute;
        }

        /// <summary>
        /// Wraps attributes in a minimal generic-netlink reply header.
        /// </summary>
        private static byte[] CreateNetlinkMessage(params byte[][] attributes)
        {
            var message = new byte[20 + attributes.Sum(attribute => attribute.Length)];
            int offset  = 20;

            foreach (var attribute in attributes)
            {
                Array.Copy(attribute, 0, message, offset, attribute.Length);
                offset += attribute.Length;
            }

            BitConverter.GetBytes((uint)message.Length).CopyTo(message, 0);

            return message;
        }

        /// <summary>
        /// Encodes a netlink reply header and payload for the fixture.
        /// </summary>
        /// <param name="type">The message type.</param>
        /// <param name="flags">The message flags.</param>
        /// <param name="sequence">The request sequence number.</param>
        /// <param name="sender">The sender port ID.</param>
        /// <param name="payload">The bytes after the netlink header.</param>
        /// <returns>The encoded reply.</returns>
        private static byte[] CreateNetlinkReply(ushort type, ushort flags, uint sequence, uint sender, byte[] payload)
        {
            var message = new byte[16 + payload.Length];

            BitConverter.GetBytes((uint)message.Length).CopyTo(message, 0);
            BitConverter.GetBytes(type    ).CopyTo(message,  4);
            BitConverter.GetBytes(flags   ).CopyTo(message,  6);
            BitConverter.GetBytes(sequence).CopyTo(message,  8);
            BitConverter.GetBytes(sender  ).CopyTo(message, 12);
            payload                        .CopyTo(message, 16);

            return message;
        }

        /// <summary>
        /// Encodes a kernel generic-netlink reply for the specified request.
        /// </summary>
        /// <param name="familyID">The family of the reply.</param>
        /// <param name="sequence">The corresponding request sequence.</param>
        /// <param name="attributes">The encoded reply attributes.</param>
        /// <returns>The datagram containing the reply.</returns>
        private static byte[] CreateNetlinkWirelessReply(ushort familyID, uint sequence, params byte[][] attributes)
        {
            var payload = new byte[4].Concat(attributes.SelectMany(attribute => attribute)).ToArray();

            return CreateNetlinkReply(familyID, 0, sequence, 0, payload);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Supplies synthetic wireless association metadata.
        /// </summary>
        private sealed class ScriptedWirelessLinkReader : ILinuxWirelessLinkReader
        {
            #region Properties

            /// <summary>
            /// Gets or sets whether the association request fails.
            /// </summary>
            public bool Unavailable { get; set; }

            /// <summary>
            /// Gets the wireless interface name used for the request.
            /// </summary>
            public string RequestedInterface { get; private set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public void ReadWirelessLink(string interfaceName, LinuxWirelessLinkInfo result)
            {
                RequestedInterface = interfaceName;

                if (Unavailable)
                {
                    throw new IOException("The synthetic association is unavailable.");
                }

                result.NetworkName = "Test association";
                result.ReceiveRateBitsPerSecond = 1_000_000;
            }

            #endregion
        }

        /// <summary>
        /// Provides a fixed sequence of generic-netlink datagrams and records outgoing requests.
        /// </summary>
        private sealed class ScriptedNetlinkSocket : ILinuxNetlinkSocket
        {
            #region Constructor

            /// <summary>
            /// Queues the synthetic datagrams in receive order.
            /// </summary>
            /// <param name="datagrams">The datagrams delivered by successive reads.</param>
            public ScriptedNetlinkSocket(params byte[][] datagrams)
            {
                _datagrams = new Queue<byte[]>(datagrams);
            }

            #endregion

            #region Fields

            /// <summary>
            /// Contains available receive datagrams.
            /// </summary>
            private readonly Queue<byte[]> _datagrams;

            #endregion

            #region Properties

            /// <summary>
            /// Gets the sent requests in send order.
            /// </summary>
            public List<byte[]> Requests { get; } = new();

            /// <summary>
            /// Gets the number of datagrams still pending.
            /// </summary>
            public int RemainingDatagrams => _datagrams.Count;

            /// <summary>
            /// Gets or sets whether sending a datagram can succeed.
            /// </summary>
            public bool CanSend { get; set; } = true;

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool Send(byte[] request)
            {
                Requests.Add(request);

                return CanSend;
            }

            /// <inheritdoc/>
            public int Receive(byte[] buffer, int timeoutMilliseconds)
            {
                if (_datagrams.Count == 0)
                {
                    return 0;
                }

                var next = _datagrams.Dequeue();
                next.CopyTo(buffer, 0);

                return next.Length;
            }

            /// <inheritdoc/>
            public void Dispose()
            {
            }

            #endregion
        }

        #endregion
    }
}
