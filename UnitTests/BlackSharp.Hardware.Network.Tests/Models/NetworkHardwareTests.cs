// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Network.Models;
using BlackSharp.Hardware.Network.Provider;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace BlackSharp.Hardware.Network.Tests.Models
{
    /// <summary>
    /// Verifies the behavior of network hardware.
    /// </summary>
    [TestClass]
    public sealed class NetworkHardwareTests
    {
        #region Public

        /// <summary>
        /// Verifies that hardware exposes identity information and cumulative sensors.
        /// </summary>
        [TestMethod]
        public void HardwareExposesIdentityInformationAndCumulativeSensors()
        {
            // Arrange
            var enumerator = new FakeNetworkInterfaceEnumerator();

            enumerator.SetSnapshots(NetworkTestData.CreateSnapshot());

            using var provider = new NetworkHardwareProvider(enumerator, NetworkTestData.CreateOptions());

            // Act
            var hardware = provider.DiscoverNetworkHardware().Single();

            // Assert
            Assert.AreEqual("Network/adapter_1"               , hardware.ID          );
            Assert.AreEqual("Ethernet"                        , hardware.Name        );
            Assert.AreEqual(HardwareType.Network              , hardware.HardwareType);
            Assert.AreEqual("Intel Corporation"               , hardware.Manufacturer);
            Assert.AreEqual("Intel Ethernet Controller I226-V", hardware.Model       );
            Assert.AreEqual("00-11-22-33-44-55"               , hardware.SerialNumber);

            Assert.IsTrue(hardware.LastRefreshSucceeded);

            Assert.AreEqual(0, hardware.Controls.Count   );
            Assert.AreEqual(0, hardware.SubHardware.Count);

            AssertInformation(hardware, "Receive Buffer Size" , "512 descriptors");
            AssertInformation(hardware, "Transmit Buffer Size", "256 descriptors");
            AssertInformation(hardware, "Vendor ID"           , "0x8086"         );

            Assert.IsFalse(hardware.Information.Any(item => item.ID == hardware.ID + "/Information/CurrentReceiveLinkSpeed" ));
            Assert.IsFalse(hardware.Information.Any(item => item.ID == hardware.ID + "/Information/CurrentTransmitLinkSpeed"));
            Assert.IsFalse(hardware.Information.Any(item => item.ID == hardware.ID + "/Information/MaximumLinkSpeed"        ));

            Assert.AreEqual(1, hardware.Information.Single(item => item.Name == "MAC Addresses").Children.Count);
            Assert.AreEqual(2, hardware.Information.Single(item => item.Name == "IP Addresses").Children.Count );

            AssertSensor(hardware, "Data Downloaded"    , SensorType.Data      , "B"      ,  10_000_000.0);
            AssertSensor(hardware, "Data Uploaded"      , SensorType.Data      , "B"      ,   5_000_000.0);
            AssertSensor(hardware, "Receive Link Speed" , SensorType.Throughput, "B/s"    ,  12_500_000.0);
            AssertSensor(hardware, "Transmit Link Speed", SensorType.Throughput, "B/s"    ,  12_500_000.0);
            AssertSensor(hardware, "Maximum Link Speed" , SensorType.Throughput, "B/s"    , 312_500_000.0);
            AssertSensor(hardware, "Packets Received"   , SensorType.Data      , "packets",        1010.0);
            AssertSensor(hardware, "Packets Sent"       , SensorType.Data      , "packets",         505.0);
            AssertSensor(hardware, "Receive Errors"     , SensorType.Data      , "packets",           4.0);

            Assert.IsFalse(hardware.Sensors.Any(sensor => sensor.Name == "Download Speed"));

            var report = hardware.GetReport();

            StringAssert.Contains(report, "Maximum Link Speed: 2.5 Gbit/s"      );
            StringAssert.Contains(report, "Receive Buffer Size: 512 descriptors");
            StringAssert.Contains(report, "192.0.2.10"                          );
        }

        /// <summary>
        /// Verifies that refresh calculates transfer rates and full duplex utilization.
        /// </summary>
        [TestMethod]
        public void Refresh_CalculatesTransferRatesAndFullDuplexUtilization()
        {
            // Arrange
            var enumerator = new FakeNetworkInterfaceEnumerator();

            enumerator.SetSnapshots(NetworkTestData.CreateSnapshot());

            using var provider = new NetworkHardwareProvider(enumerator, NetworkTestData.CreateOptions());

            var hardware = provider.DiscoverNetworkHardware().Single();

            var next = NetworkTestData.CreateSnapshot(
                timestamp: 2_000,
                bytesReceived: 20 * NetworkTestData.MB,
                bytesSent: 10 * NetworkTestData.MB);

            enumerator.SetSnapshots(next);

            // Act
            hardware.Refresh();

            // Assert
            AssertSensor(hardware, "Download Speed"      , SensorType.Throughput, "B/s", 10_000_000.0);
            AssertSensor(hardware, "Upload Speed"        , SensorType.Throughput, "B/s",  5_000_000.0);
            AssertSensor(hardware, "Download Utilization", SensorType.Load      , "%"  , 80.0, 0.00001);
            AssertSensor(hardware, "Upload Utilization"  , SensorType.Load      , "%"  , 40.0, 0.00001);
            AssertSensor(hardware, "Network Utilization" , SensorType.Load      , "%"  , 80.0, 0.00001);
            AssertSensor(hardware, "Data Downloaded"     , SensorType.Data      , "B"  , 20_000_000.0);
            AssertSensor(hardware, "Data Uploaded"       , SensorType.Data      , "B"  , 10_000_000.0);
        }

        /// <summary>
        /// Verifies that refresh uses directional link speeds.
        /// </summary>
        [TestMethod]
        public void Refresh_UsesDirectionalLinkSpeeds()
        {
            // Arrange
            var initial = NetworkTestData.CreateSnapshot();

            initial.ReceiveLinkSpeedBitsPerSecond  = 200_000_000;
            initial.TransmitLinkSpeedBitsPerSecond = 50_000_000;

            var enumerator = new FakeNetworkInterfaceEnumerator();

            enumerator.SetSnapshots(initial);

            using var provider = new NetworkHardwareProvider(enumerator, NetworkTestData.CreateOptions());

            var hardware = provider.DiscoverNetworkHardware().Single();

            var next = NetworkTestData.CreateSnapshot(
                timestamp: 2_000,
                bytesReceived: 20 * NetworkTestData.MB,
                bytesSent: 10 * NetworkTestData.MB);

            next.ReceiveLinkSpeedBitsPerSecond  = 200_000_000;
            next.TransmitLinkSpeedBitsPerSecond = 50_000_000;

            enumerator.SetSnapshots(next);

            // Act
            hardware.Refresh();

            // Assert
            AssertSensor(hardware, "Receive Link Speed"  , SensorType.Throughput, "B/s", 25_000_000.0);
            AssertSensor(hardware, "Transmit Link Speed" , SensorType.Throughput, "B/s",  6_250_000.0);
            AssertSensor(hardware, "Download Utilization", SensorType.Load      , "%"  , 40.0, 0.00001);
            AssertSensor(hardware, "Upload Utilization"  , SensorType.Load      , "%"  , 80.0, 0.00001);
            AssertSensor(hardware, "Network Utilization" , SensorType.Load      , "%"  , 80.0, 0.00001);
        }

        /// <summary>
        /// Verifies transfer-rate handling after a counter reset.
        /// </summary>
        [TestMethod]
        public void CounterResetDoesNotPublishTransferSpike()
        {
            // Arrange
            var enumerator = new FakeNetworkInterfaceEnumerator();

            enumerator.SetSnapshots(NetworkTestData.CreateSnapshot());

            using var provider = new NetworkHardwareProvider(enumerator, NetworkTestData.CreateOptions());

            var hardware = provider.DiscoverNetworkHardware().Single();

            enumerator.SetSnapshots(
                NetworkTestData.CreateSnapshot(
                    timestamp: 2_000,
                    bytesReceived: 20 * NetworkTestData.MB,
                    bytesSent: 10 * NetworkTestData.MB));

            // Act
            hardware.Refresh();

            // Assert
            Assert.AreEqual(10_000_000.0, GetSensor(hardware, "Download Speed").Value);

            enumerator.SetSnapshots(
                NetworkTestData.CreateSnapshot(
                    timestamp: 3_000,
                    bytesReceived: NetworkTestData.MB,
                    bytesSent: NetworkTestData.MB));

            hardware.Refresh();

            Assert.IsNull(GetSensor(hardware, "Download Speed").Value);
            Assert.IsNull(GetSensor(hardware, "Upload Speed").Value);
            Assert.IsNull(GetSensor(hardware, "Network Utilization").Value);

            AssertSensor(hardware, "Data Downloaded", SensorType.Data, "B", 1_000_000.0);
        }

        /// <summary>
        /// Verifies that missing link speed leaves utilization unavailable but keeps rates.
        /// </summary>
        [TestMethod]
        public void MissingLinkSpeedLeavesUtilizationUnavailableButKeepsRates()
        {
            // Arrange
            var initial = NetworkTestData.CreateSnapshot();

            initial.ReceiveLinkSpeedBitsPerSecond  = null;
            initial.TransmitLinkSpeedBitsPerSecond = null;

            var enumerator = new FakeNetworkInterfaceEnumerator();

            enumerator.SetSnapshots(initial);

            using var provider = new NetworkHardwareProvider(enumerator, NetworkTestData.CreateOptions());

            var hardware = provider.DiscoverNetworkHardware().Single();

            var next = NetworkTestData.CreateSnapshot(
                timestamp: 2_000,
                bytesReceived: 12 * NetworkTestData.MB,
                bytesSent: 6 * NetworkTestData.MB);

            next.ReceiveLinkSpeedBitsPerSecond  = null;
            next.TransmitLinkSpeedBitsPerSecond = null;

            enumerator.SetSnapshots(next);

            // Act
            hardware.Refresh();

            // Assert
            AssertSensor(hardware, "Download Speed", SensorType.Throughput, "B/s", 2_000_000.0);
            AssertSensor(hardware, "Upload Speed"  , SensorType.Throughput, "B/s", 1_000_000.0);

            Assert.IsFalse(hardware.Sensors.Any(sensor => sensor.Name == "Network Utilization"));
        }

        /// <summary>
        /// Verifies utilization capping and sample-interval validation for rates.
        /// </summary>
        [TestMethod]
        public void UtilizationIsCappedAndInvalidSampleIntervalDoesNotPublishRates()
        {
            // Arrange
            var initial = NetworkTestData.CreateSnapshot();

            initial.ReceiveLinkSpeedBitsPerSecond  = 10_000_000;
            initial.TransmitLinkSpeedBitsPerSecond = 10_000_000;

            var enumerator = new FakeNetworkInterfaceEnumerator();

            enumerator.SetSnapshots(initial);

            using var provider = new NetworkHardwareProvider(enumerator, NetworkTestData.CreateOptions());

            var hardware = provider.DiscoverNetworkHardware().Single();

            var next = NetworkTestData.CreateSnapshot(
                timestamp: 2_000,
                bytesReceived: 20 * NetworkTestData.MB,
                bytesSent: 10 * NetworkTestData.MB);

            next.ReceiveLinkSpeedBitsPerSecond  = 10_000_000;
            next.TransmitLinkSpeedBitsPerSecond = 10_000_000;

            enumerator.SetSnapshots(next);

            // Act
            hardware.Refresh();

            // Assert
            AssertSensor(hardware, "Network Utilization", SensorType.Load, "%", 100.0);

            // Arrange
            var invalidInterval = next.Clone();

            invalidInterval.BytesReceived += NetworkTestData.MB;
            invalidInterval.BytesSent     += NetworkTestData.MB;

            enumerator.SetSnapshots(invalidInterval);

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsNull(GetSensor(hardware, "Download Speed").Value);
            Assert.IsNull(GetSensor(hardware, "Upload Speed").Value);
            Assert.IsNull(GetSensor(hardware, "Network Utilization").Value);
        }

        /// <summary>
        /// Verifies that failed refresh sets status and retains last cumulative values.
        /// </summary>
        [TestMethod]
        public void FailedRefreshSetsStatusAndRetainsLastCumulativeValues()
        {
            // Arrange
            var enumerator = new FakeNetworkInterfaceEnumerator();

            enumerator.SetSnapshots(NetworkTestData.CreateSnapshot());

            using var provider = new NetworkHardwareProvider(enumerator, NetworkTestData.CreateOptions());

            var hardware = provider.DiscoverNetworkHardware().Single();

            enumerator.SetSnapshots(
                NetworkTestData.CreateSnapshot(
                    timestamp: 2_000,
                    bytesReceived: 20 * NetworkTestData.MB,
                    bytesSent: 10 * NetworkTestData.MB));

            hardware.Refresh();

            enumerator.ThrowOnRead = true;

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsFalse(hardware.LastRefreshSucceeded);

            Assert.IsNull(GetSensor(hardware, "Download Speed").Value);

            AssertSensor(hardware, "Data Downloaded", SensorType.Data, "B", 20_000_000.0);
        }

        /// <summary>
        /// Verifies that refresh updates live sensor values but defers adapter metadata changes to rediscovery.
        /// </summary>
        [TestMethod]
        public void Refresh_UpdatesLiveReadingsWithoutRebuildingStaticInformation()
        {
            // Arrange
            var enumerator = new FakeNetworkInterfaceEnumerator();

            enumerator.SetSnapshots(NetworkTestData.CreateSnapshot());

            using var provider = new NetworkHardwareProvider(enumerator, NetworkTestData.CreateOptions());

            var hardware           = provider.DiscoverNetworkHardware().Single();
            var initialInformation = hardware.Information;

            var next = NetworkTestData.CreateSnapshot(timestamp: 2_000);

            next.OperationalStatus = OperationalStatus.Down;
            next.IPAddresses = new[]
            {
                new NetworkAddressInfo
                {
                    Address       = "198.51.100.20",
                    AddressFamily = AddressFamily.InterNetwork,
                    PrefixLength  = 25,
                },
            };

            next.WirelessNetworkName          = "Test Wi-Fi";
            next.WirelessSignalQualityPercent = 72.5;

            enumerator.SetSnapshots(next);

            // Act
            hardware.Refresh();

            // Assert
            Assert.AreSame(initialInformation, hardware.Information);

            AssertInformation(hardware, "Operational Status", "Up");

            Assert.IsFalse(hardware.Information.Any(item => item.Name == "Network Name (SSID)"));

            var ipAddresses = hardware.Information.Single(item => item.Name == "IP Addresses");

            Assert.AreEqual(2           , ipAddresses.Children.Count  );
            Assert.AreEqual("192.0.2.10", ipAddresses.Children[0].Name);

            AssertSensor(hardware, "Wi-Fi Signal Quality", SensorType.Load, "%", 72.5);

            provider.DiscoverNetworkHardware();

            Assert.AreNotSame(initialInformation, hardware.Information);

            AssertInformation(hardware, "Operational Status" , "Down"      );
            AssertInformation(hardware, "Network Name (SSID)", "Test Wi-Fi");

            Assert.IsFalse(hardware.Information.Any(item => item.ID == hardware.ID + "/Information/SignalQuality"));

            AssertSensor(hardware, "Wi-Fi Signal Quality", SensorType.Load, "%", 72.5);

            ipAddresses = hardware.Information.Single(item => item.Name == "IP Addresses");

            Assert.AreEqual(1              , ipAddresses.Children.Count  );
            Assert.AreEqual("198.51.100.20", ipAddresses.Children[0].Name);
        }

        #endregion

        #region Private

        /// <summary>
        /// Asserts information.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="expectedValue">The expected value used by the operation.</param>
        private static void AssertInformation(NetworkHardware hardware, string name, string expectedValue)
        {
            var information = hardware.Information.Single(item => item.Name == name);

            Assert.AreEqual(expectedValue, information.Value);
        }

        /// <summary>
        /// Verifies that get sensor.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The requested sensor.</returns>
        private static ISensor GetSensor(NetworkHardware hardware, string name)
        {
            return hardware.Sensors.Single(sensor => sensor.Name == name);
        }

        /// <summary>
        /// Asserts sensor.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="unit">The unit used by the operation.</param>
        /// <param name="expectedValue">The expected value used by the operation.</param>
        /// <param name="delta">The delta used by the operation.</param>
        private static void AssertSensor(
            NetworkHardware hardware,
            string name,
            SensorType sensorType,
            string unit,
            double expectedValue,
            double delta = 0.000001)
        {
            var sensor = hardware.Sensors.Single(item => item.Name == name);

            Assert.AreEqual(sensorType, sensor.SensorType);
            Assert.AreEqual(unit      , sensor.Unit      );

            Assert.IsTrue(sensor.Value.HasValue);

            Assert.AreEqual(expectedValue, sensor.Value.Value, delta);
        }

        #endregion
    }
}
