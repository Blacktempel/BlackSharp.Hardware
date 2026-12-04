// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.GPU.Detection;
using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Provider;
using BlackSharp.Hardware.GPU.Sensors;

namespace BlackSharp.Hardware.GPU.Tests.Provider
{
    /// <summary>
    /// Verifies the behavior of GPU hardware provider.
    /// </summary>
    [TestClass]
    public sealed partial class GPUHardwareProviderTests
    {
        #region Public

        /// <summary>
        /// Verifies that discover GPU hardware creates hardware from database matched display adapter.
        /// </summary>
        [TestMethod]
        public void DiscoverGPUHardware_CreatesHardwareFromDatabaseMatchedDisplayAdapter()
        {
            // Arrange
            var identity = new GPUDeviceIdentity(
                0,
                0x1002,
                0x744C,
                0x1002,
                0x0E3B,
                0xC8,
                new GPUPciAddress(0, 3, 0, 0),
                @"PCI\VEN_1002&DEV_744C&SUBSYS_0E3B1002&REV_C8",
                "AMD Radeon RX 7900 XTX",
                string.Empty,
                "Advanced Micro Devices, Inc.",
                "amdkmdag",
                "{4d36e968-e325-11ce-bfc1-08002be10318}\\0000",
                "PCI bus 3, device 0, function 0",
                "ACPI(_SB_)#ACPI(PCI0)#PCI(0300)",
                @"\Device\NTPNP_PCI0001",
                new GPURegistryData
                {
                    AdapterString   = "AMD Radeon RX 7900 XTX",
                    MemorySizeBytes = 24ul * 1024ul * 1024ul * 1024ul,
                });

            var readerFactory = new TestSensorReaderFactory(new TestGPUSensorReader());

            var provider      = new GPUHardwareProvider(
                new TestGPUDeviceEnumerator(identity),
                new GPUHardwareProviderOptions(),
                readerFactory);

            // Act
            var hardware = provider.DiscoverGPUHardware();

            // Assert
            Assert.AreEqual(1                       , hardware.Count               );
            Assert.AreEqual(HardwareType.GPU        , hardware[0].HardwareType     );
            Assert.AreEqual("AMD"                   , hardware[0].Manufacturer     );
            Assert.AreEqual("AMD Radeon RX 7900 XTX", hardware[0].Name             );
            Assert.AreEqual(10                      , hardware[0].Sensors.Count    );
            Assert.AreEqual(0                       , hardware[0].Information.Count);

            AssertSensor(hardware[0].Sensors, "GPU Core"             , SensorType.Temperature,            62.0);
            AssertSensor(hardware[0].Sensors, "GPU Fan"              , SensorType.Fan        ,         1_525.0);
            AssertSensor(hardware[0].Sensors, "GPU Package"          , SensorType.Power      ,           145.0);
            AssertSensor(hardware[0].Sensors, "GPU Core"             , SensorType.Clock      , 2_450_000_000.0);
            AssertSensor(hardware[0].Sensors, "GPU Core"             , SensorType.Voltage    ,             1.05);
            AssertSensor(hardware[0].Sensors, "GPU Core Load"        , SensorType.Load       ,            23.5);
            AssertSensor(hardware[0].Sensors, "GPU 3D Load"          , SensorType.Load       ,            12.25);
            AssertSensor(hardware[0].Sensors, "GPU Compute Load"     , SensorType.Load       ,             2.5);
            AssertSensor(hardware[0].Sensors, "Dedicated Memory Used", SensorType.Data       , 4_096_000_000.0);
            AssertSensor(hardware[0].Sensors, "Shared Memory Used"   , SensorType.Data       ,   512_000_000.0);

            var rediscoveredHardware = provider.DiscoverGPUHardware();

            Assert.AreSame(hardware[0], rediscoveredHardware[0]);

            Assert.AreEqual(1, readerFactory.CreateCount);
        }

        /// <summary>
        /// Verifies that discover GPU hardware uses more complete reader name.
        /// </summary>
        [TestMethod]
        public void DiscoverGPUHardware_UsesMoreCompleteReaderName()
        {
            // Arrange
            var identity = new GPUDeviceIdentity(
                0,
                0x1002,
                0x15C8,
                null,
                null,
                null,
                new GPUPciAddress(0, 15, 0, 0),
                @"PCI\VEN_1002&DEV_15C8&SUBSYS_00000000&REV_C5",
                "AMD Radeon 740M Graphic",
                string.Empty,
                "Advanced Micro Devices, Inc.",
                "amdkmdag",
                "{4d36e968-e325-11ce-bfc1-08002be10318}\\0002",
                "PCI bus 15, device 0, function 0",
                "ACPI(_SB_)#ACPI(PCI0)#PCI(0F00)",
                @"\Device\NTPNP_PCI0003",
                new GPURegistryData());

            var provider = new GPUHardwareProvider(
                new TestGPUDeviceEnumerator(identity),
                new GPUHardwareProviderOptions(),
                new TestSensorReaderFactory(new TestGPUNameReader("AMD Radeon 740M Graphics")));

            // Act
            var hardware = provider.DiscoverGPUHardware().Single();

            // Assert
            Assert.AreEqual("AMD Radeon 740M Graphics", hardware.Name );
            Assert.AreEqual("AMD Radeon 740M Graphics", hardware.Model);
        }

        /// <summary>
        /// Verifies that discover GPU hardware keeps longer Windows name over short reader name.
        /// </summary>
        [TestMethod]
        public void DiscoverGPUHardware_KeepsLongerWindowsNameOverShortReaderName()
        {
            // Arrange
            var identity = new GPUDeviceIdentity(
                0,
                0x10DE,
                0x2684,
                null,
                null,
                null,
                new GPUPciAddress(0, 1, 0, 0),
                @"PCI\VEN_10DE&DEV_2684&SUBSYS_00000000&REV_A1",
                "NVIDIA GeForce RTX 4090 Full Windows Name",
                string.Empty,
                "NVIDIA",
                "nvlddmkm",
                "{4d36e968-e325-11ce-bfc1-08002be10318}\\0003",
                "PCI bus 1, device 0, function 0",
                "ACPI(_SB_)#ACPI(PCI0)#PCI(0100)",
                @"\Device\NTPNP_PCI0004",
                new GPURegistryData());

            var provider = new GPUHardwareProvider(
                new TestGPUDeviceEnumerator(identity),
                new GPUHardwareProviderOptions(),
                new TestSensorReaderFactory(new TestGPUNameReader("NVIDIA GeForce RTX 4090")));

            // Act
            var hardware = provider.DiscoverGPUHardware().Single();

            // Assert
            Assert.AreEqual("NVIDIA GeForce RTX 4090 Full Windows Name", hardware.Name);
        }

        /// <summary>
        /// Verifies that discover GPU hardware exposes multiple GPU fan sensors.
        /// </summary>
        [TestMethod]
        public void DiscoverGPUHardware_ExposesMultipleGpuFanSensors()
        {
            // Arrange
            var identity = new GPUDeviceIdentity(
                0,
                0x10DE,
                0x2D04,
                null,
                null,
                null,
                new GPUPciAddress(0, 1, 0, 0),
                @"PCI\VEN_10DE&DEV_2D04&SUBSYS_00000000&REV_A1",
                "NVIDIA GeForce RTX 5060 Ti",
                string.Empty,
                "NVIDIA",
                "nvlddmkm",
                "{4d36e968-e325-11ce-bfc1-08002be10318}\\0006",
                "PCI bus 1, device 0, function 0",
                "ACPI(_SB_)#ACPI(PCI0)#PCI(0100)",
                @"\Device\NTPNP_PCI0006",
                new GPURegistryData());

            var provider = new GPUHardwareProvider(
                new TestGPUDeviceEnumerator(identity),
                new GPUHardwareProviderOptions(),
                new TestSensorReaderFactory(new TestMultiFanSensorReader()));

            // Act
            var hardware = provider.DiscoverGPUHardware().Single();

            // Assert
            AssertSensor(hardware.Sensors, "GPU Fan"       , SensorType.Fan  , 1100.0);
            AssertSensor(hardware.Sensors, "GPU Fan Duty"  , SensorType.Level, 35.0  );
            AssertSensor(hardware.Sensors, "GPU Fan 2"     , SensorType.Fan  , 1250.0);
            AssertSensor(hardware.Sensors, "GPU Fan 2 Duty", SensorType.Level, 42.0  );
        }

        /// <summary>
        /// Verifies that discover GPU hardware exposes hot spot detail temperature sensors.
        /// </summary>
        [TestMethod]
        public void DiscoverGPUHardware_ExposesHotSpotDetailTemperatureSensors()
        {
            // Arrange
            var identity = CreateNvidiaRtx5060TiIdentity();

            var provider = new GPUHardwareProvider(
                new TestGPUDeviceEnumerator(identity),
                new GPUHardwareProviderOptions(),
                new TestSensorReaderFactory(new TestHotSpotTemperatureSensorReader()));

            // Act
            var hardware = provider.DiscoverGPUHardware().Single();

            // Assert
            AssertSensor(hardware.Sensors, "GPU Hot Spot"         , SensorType.Temperature, 84.0);
            AssertSensor(hardware.Sensors, "GPU Hot Spot Sensor 1", SensorType.Temperature, 80.0);
            AssertSensor(hardware.Sensors, "GPU Hot Spot Sensor 2", SensorType.Temperature, 81.0);
            AssertSensor(hardware.Sensors, "GPU Hot Spot Sensor 3", SensorType.Temperature, 82.0);
            AssertSensor(hardware.Sensors, "GPU Hot Spot Sensor 4", SensorType.Temperature, 83.0);
            AssertSensor(hardware.Sensors, "GPU Hot Spot Sensor 5", SensorType.Temperature, 84.0);
            AssertSensor(hardware.Sensors, "GPU Hot Spot Sensor 6", SensorType.Temperature, 79.0);
        }

        /// <summary>
        /// Verifies that discover GPU hardware exposes extended GPU telemetry sensors.
        /// </summary>
        [TestMethod]
        public void DiscoverGPUHardware_ExposesExtendedGpuTelemetrySensors()
        {
            // Arrange
            var identity = new GPUDeviceIdentity(
                0,
                0x8086,
                0x56A0,
                null,
                null,
                null,
                new GPUPciAddress(0, 3, 0, 0),
                @"PCI\VEN_8086&DEV_56A0&SUBSYS_00000000&REV_08",
                "Intel Arc A770 Graphics",
                string.Empty,
                "Intel",
                "igdkmdnd64",
                "{4d36e968-e325-11ce-bfc1-08002be10318}\\0007",
                "PCI bus 3, device 0, function 0",
                "ACPI(_SB_)#ACPI(PCI0)#PCI(0300)",
                @"\Device\NTPNP_PCI0007",
                new GPURegistryData());

            var provider = new GPUHardwareProvider(
                new TestGPUDeviceEnumerator(identity),
                new GPUHardwareProviderOptions(),
                new TestSensorReaderFactory(new TestExtendedTelemetryReader()));

            // Act
            var hardware = provider.DiscoverGPUHardware().Single();

            // Assert
            AssertSensor(hardware.Sensors, "GPU VRAM VRM"     , SensorType.Temperature,         71.0 );
            AssertSensor(hardware.Sensors, "GPU Liquid"       , SensorType.Temperature,         34.0 );
            AssertSensor(hardware.Sensors, "GPU PLX"          , SensorType.Temperature,         55.0 );
            AssertSensor(hardware.Sensors, "GPU Memory Read"  , SensorType.Throughput , 123_000_000.0);
            AssertSensor(hardware.Sensors, "GPU Memory Write" , SensorType.Throughput ,  45_000_000.0);
            AssertSensor(hardware.Sensors, "PCIe RX"          , SensorType.Throughput ,  12_000_000.0);
            AssertSensor(hardware.Sensors, "PCIe Link Width"  , SensorType.Data       ,          16.0);
            AssertSensor(hardware.Sensors, "GPU PSU"          , SensorType.Current    ,          18.5);
            AssertSensor(hardware.Sensors, "GPU Reset Reasons", SensorType.Other      ,           1.0);
        }

        /// <summary>
        /// Verifies that rediscovery recovers vendor API state in the retained hardware reader.
        /// </summary>
        [TestMethod]
        public void RediscoverHardware_PreparesRetainedVendorApiReader()
        {
            // Arrange
            var identity = CreateNvidiaRtx5060TiIdentity();
            var reader   = new TestVendorApiRecoveryReader();

            var provider = new GPUHardwareProvider(
                new TestGPUDeviceEnumerator(identity),
                new GPUHardwareProviderOptions(),
                new TestSensorReaderFactory(reader));

            var initial = provider.DiscoverGPUHardware().Single();

            // Act
            var rediscovered = provider.RediscoverHardware().Single();

            // Assert
            Assert.AreSame(initial, rediscovered);

            Assert.AreEqual(1, reader.PrepareCount);
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create NVIDIA rtx 5060 ti identity.
        /// </summary>
        /// <returns>A new NVIDIA rtx 5060 ti identity instance.</returns>
        private static GPUDeviceIdentity CreateNvidiaRtx5060TiIdentity()
        {
            return new GPUDeviceIdentity(
                0,
                0x10DE,
                0x2D04,
                null,
                null,
                null,
                new GPUPciAddress(0, 1, 0, 0),
                @"PCI\VEN_10DE&DEV_2D04&SUBSYS_00000000&REV_A1",
                "NVIDIA GeForce RTX 5060 Ti",
                string.Empty,
                "NVIDIA",
                "nvlddmkm",
                "{4d36e968-e325-11ce-bfc1-08002be10318}\\0006",
                "PCI bus 1, device 0, function 0",
                "ACPI(_SB_)#ACPI(PCI0)#PCI(0100)",
                @"\Device\NTPNP_PCI0006",
                new GPURegistryData());
        }

        /// <summary>
        /// Asserts a sensor exposed by the GPU provider.
        /// </summary>
        /// <param name="sensors">The sensors used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="expectedValue">The expected value used by the operation.</param>
        private static void AssertSensor(IReadOnlyList<ISensor> sensors, string name, SensorType sensorType, double expectedValue)
        {
            var sensor = sensors.Single(item => item.Name == name && item.SensorType == sensorType);

            Assert.AreEqual(sensorType, sensor.SensorType);
            Assert.AreEqual(expectedValue, sensor.Value.Value, 0.001);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Supplies the fixture reader and records how often the provider requests it.
        /// </summary>
        private sealed class TestSensorReaderFactory : IGPUSensorReaderFactory
        {
            #region Constructor

            /// <summary>
            /// Initializes the source with a fixture reader.
            /// </summary>
            /// <param name="reader">The test reader to return.</param>
            public TestSensorReaderFactory(IGPUSensorReader reader)
            {
                _reader = reader;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the reader for the fixture adapter.
            /// </summary>
            private readonly IGPUSensorReader _reader;

            #endregion

            #region Properties

            /// <summary>
            /// Gets the number of requests made by the provider.
            /// </summary>
            public int CreateCount { get; private set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public IGPUSensorReader Create(GPUDeviceIdentity identity)
            {
                ++CreateCount;

                return _reader ?? throw new InvalidOperationException();
            }

            #endregion
        }

        /// <summary>
        /// Discovers test GPU device entries exposed by the system.
        /// </summary>
        sealed class TestGPUDeviceEnumerator : IGPUDeviceEnumerator
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="TestGPUDeviceEnumerator"/> class.
            /// </summary>
            /// <param name="identities">The identities used by the operation.</param>
            public TestGPUDeviceEnumerator(params GPUDeviceIdentity[] identities)
            {
                _identities = identities;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the known identities entries used by this component.
            /// </summary>
            private readonly IReadOnlyList<GPUDeviceIdentity> _identities;

            #endregion

            #region Public

            /// <inheritdoc/>
            public IReadOnlyList<GPUDeviceIdentity> GetDisplayAdapters()
            {
                return _identities;
            }

            #endregion
        }

        /// <summary>
        /// Reads test GPU sensor data from the underlying device or platform.
        /// </summary>
        sealed class TestGPUSensorReader : IGPUSensorReader
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="TestGPUSensorReader"/> class.
            /// </summary>
            public TestGPUSensorReader()
                : this(null)
            {
            }

            /// <summary>
            /// Initializes a new instance of the <see cref="TestGPUSensorReader"/> class.
            /// </summary>
            /// <param name="snapshot">The snapshot used by the operation.</param>
            public TestGPUSensorReader(GPULiveSensorSnapshot snapshot)
            {
                _snapshot = snapshot;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the snapshot state associated with this instance.
            /// </summary>
            private readonly GPULiveSensorSnapshot _snapshot;

            #endregion

            #region Public

            /// <inheritdoc/>
            public GPULiveSensorSnapshot Read(int physicalAdapterIndex)
            {
                if (_snapshot != null)
                {
                    return _snapshot;
                }

                return new GPULiveSensorSnapshot
                {
                    CoreTemperature       = 62.0,
                    FanRpm                = 1525.0,
                    PackagePower          = 145.0,
                    CoreClock             = 2450.0,
                    CoreVoltage           = 1.05,
                    CoreLoad              = 23.5,
                    ThreeDLoad            = 12.25,
                    ComputeLoad           = 2.5,
                    DedicatedMemoryUsedMB = 4096.0,
                    SharedMemoryUsedMB    = 512.0,
                };
            }

            #endregion
        }

        /// <summary>
        /// Reads test GPU data and records serialized vendor API recovery requests.
        /// </summary>
        sealed class TestVendorApiRecoveryReader : IGPUSensorReader, IGPUVendorApiRecovery
        {
            #region Properties

            /// <summary>
            /// Gets the number of rediscovery preparation calls.
            /// </summary>
            public int PrepareCount { get; private set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public void PrepareForRediscovery()
            {
                PrepareCount++;
            }

            /// <inheritdoc/>
            public GPULiveSensorSnapshot Read(int physicalAdapterIndex)
            {
                return new GPULiveSensorSnapshot
                {
                    CoreTemperature = 55.0,
                };
            }

            #endregion
        }

        /// <summary>
        /// Reads test GPU name data from the underlying device or platform.
        /// </summary>
        sealed class TestGPUNameReader : IGPUSensorReader
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="TestGPUNameReader"/> class.
            /// </summary>
            /// <param name="deviceName">The device name involved in the operation.</param>
            public TestGPUNameReader(string deviceName)
            {
                _deviceName = deviceName;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the device name state associated with this instance.
            /// </summary>
            private readonly string _deviceName;

            #endregion

            #region Public

            /// <inheritdoc/>
            public GPULiveSensorSnapshot Read(int physicalAdapterIndex)
            {
                return new GPULiveSensorSnapshot
                {
                    DeviceName = _deviceName,
                };
            }

            #endregion
        }

        /// <summary>
        /// Reads test multi fan sensor data from the underlying device or platform.
        /// </summary>
        sealed class TestMultiFanSensorReader : IGPUSensorReader
        {
            #region Public

            /// <inheritdoc/>
            public GPULiveSensorSnapshot Read(int physicalAdapterIndex)
            {
                var snapshot = new GPULiveSensorSnapshot();

                snapshot.SetFan(0, 1100.0, 35.0);
                snapshot.SetFan(1, 1250.0, 42.0);

                return snapshot;
            }

            #endregion
        }

        /// <summary>
        /// Reads test hot spot temperature sensor data from the underlying device or platform.
        /// </summary>
        sealed class TestHotSpotTemperatureSensorReader : IGPUSensorReader
        {
            #region Public

            /// <inheritdoc/>
            public GPULiveSensorSnapshot Read(int physicalAdapterIndex)
            {
                var snapshot = new GPULiveSensorSnapshot();

                snapshot.SetHotSpotTemperatureSensor(0, 80.0);
                snapshot.SetHotSpotTemperatureSensor(1, 81.0);
                snapshot.SetHotSpotTemperatureSensor(2, 82.0);
                snapshot.SetHotSpotTemperatureSensor(3, 83.0);
                snapshot.SetHotSpotTemperatureSensor(4, 84.0);
                snapshot.SetHotSpotTemperatureSensor(5, 79.0);

                return snapshot;
            }

            #endregion
        }

        /// <summary>
        /// Reads test extended telemetry data from the underlying device or platform.
        /// </summary>
        sealed class TestExtendedTelemetryReader : IGPUSensorReader
        {
            #region Public

            /// <inheritdoc/>
            public GPULiveSensorSnapshot Read(int physicalAdapterIndex)
            {
                return new GPULiveSensorSnapshot
                {
                    MemoryVoltageRegulatorTemperature = 71.0,
                    SocVoltageRegulatorTemperature    = 70.0,
                    LiquidTemperature                 = 34.0,
                    PlxTemperature                    = 55.0,
                    MemoryReadBandwidthMBPerSecond    = 123.0,
                    MemoryWriteBandwidthMBPerSecond   = 45.0,
                    MemoryBandwidthMBPerSecond        = 168.0,
                    PciRxThroughputMBPerSecond        = 12.0,
                    PciTxThroughputMBPerSecond        = 13.0,
                    PciLinkBandwidthMBPerSecond       = 15753.0,
                    PciLinkWidth                      = 16.0,
                    PciLinkStatus                     = 2.0,
                    PowerSupplyTemperature            = 41.0,
                    PowerSupplyCurrent                = 18.5,
                    PowerSupplyFanFault               = 1.0,
                    PowerSupplyVoltageStatus          = 2.0,
                    DeviceResetReasons                = 1.0,
                    DeviceRepairStatus                = 2.0,
                };
            }

            #endregion
        }

        #endregion
    }
}
