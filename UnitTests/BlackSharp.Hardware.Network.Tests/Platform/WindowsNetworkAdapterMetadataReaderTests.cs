// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Network.Models;
using BlackSharp.Hardware.Network.Platform;

namespace BlackSharp.Hardware.Network.Tests.Platform
{
    /// <summary>
    /// Verifies adapter metadata from an in-memory registry hierarchy.
    /// </summary>
    [TestClass]
    public sealed class WindowsNetworkAdapterMetadataReaderTests
    {
        #region Public

        /// <summary>
        /// Verifies interface matching and metadata aliases. Checks the highest supported link speed.
        /// </summary>
        [TestMethod]
        public void RegistryMetadataSelectsCorrectAdapterWithVendorAliases()
        {
            // Arrange
            const string classPath   = @"SYSTEM\CurrentControlSet\Control\Class\NetworkAdapters";
            const string interfaceID = "{0D9F20A4-3F18-4AED-9609-9CC0D7CDF55F}";

            var hive        = new FixtureNetworkRegistryKey();
            var driverClass = new FixtureNetworkRegistryKey();
            var unrelated   = new FixtureNetworkRegistryKey();
            var adapter     = new FixtureNetworkRegistryKey();
            var duplex      = new FixtureNetworkRegistryKey();
            var legacy      = new FixtureNetworkRegistryKey();
            hive.SubKeys.Add(classPath, driverClass);
            driverClass.SubKeys.Add("0000", unrelated);
            driverClass.SubKeys.Add("0001", adapter);
            adapter.SubKeys.Add(@"Ndi\params\*SpeedDuplex\enum", duplex);
            adapter.SubKeys.Add(@"Ndi\params\SpeedDuplex\enum", legacy);

            unrelated.Values.Add("NetCfgInstanceId", "not the test adapter");
            unrelated.Values.Add("DriverDesc", "Unrelated driver");
            adapter.Values.Add("NetCfgInstanceId", interfaceID);
            adapter.Values.Add("ProviderName", "   ");
            adapter.Values.Add("Manufacturer", "  Fixture Vendor  ");
            adapter.Values.Add("DriverDesc", "Dock Network Adapter");
            adapter.Values.Add("ComponentId", "physical_dock");
            adapter.Values.Add("MatchingDeviceId", @"PCI\VEN_8086&DEV_15F3");
            adapter.Values.Add("DriverVersion", "1.2.3");
            adapter.Values.Add("DriverDate", "2026-03-05");
            adapter.Values.Add("*ReceiveBuffers", -1);
            adapter.Values.Add("RxBuffers", "512");
            adapter.Values.Add("TxBuffers", 256L);
            duplex.Values.Add("0", "Auto Negotiation");
            duplex.Values.Add("1", "100 Mbps Full Duplex");
            duplex.Values.Add("2", "1 Gbps Full Duplex");
            legacy.Values.Add("4", "2,5 Gbit/s");
            legacy.Values.Add("5", "500 Kbps");

            var snapshot = new NetworkInterfaceSnapshot { ID = interfaceID.ToLowerInvariant(), Description = "Fallback" };
            var missing  = new NetworkInterfaceSnapshot { ID = "missing", DriverName = "driver already found" };

            // Act
            WindowsNetworkAdapterMetadataReader.EnrichFromRegistry(snapshot, hive, classPath);
            WindowsNetworkAdapterMetadataReader.EnrichFromRegistry(missing, hive, classPath);

            // Assert
            Assert.AreEqual("Fixture Vendor", snapshot.Manufacturer);
            Assert.AreEqual("Dock Network Adapter", snapshot.Model);
            Assert.AreEqual("physical_dock", snapshot.DriverName);
            Assert.AreEqual("1.2.3", snapshot.DriverVersion);
            Assert.AreEqual("2026-03-05", snapshot.DriverDate);
            Assert.AreEqual("0x8086", snapshot.VendorID);
            Assert.AreEqual("0x15F3", snapshot.DeviceID);
            Assert.AreEqual(512L, snapshot.ReceiveBufferSize);
            Assert.AreEqual(256L, snapshot.TransmitBufferSize);
            Assert.AreEqual(NetworkBufferSizeUnit.Descriptors, snapshot.BufferSizeUnit);
            Assert.AreEqual(2_500_000_000L, snapshot.MaximumLinkSpeedBitsPerSecond);
            Assert.AreEqual("driver already found", missing.DriverName);
            Assert.IsNull(missing.MaximumLinkSpeedBitsPerSecond);
        }

        #endregion
    }
}
