// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.GPU.FanControl;
using BlackSharp.Hardware.GPU.Hardware;
using BlackSharp.Hardware.GPU.Interop.Nvidia;
using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Models.Nvidia;
using BlackSharp.Hardware.GPU.Provider;
using BlackSharp.Hardware.GPU.Sensors;
using BlackSharp.Hardware.GPU.Sensors.Nvidia;
using System.Runtime.InteropServices;
using LinuxErrorCodes = BlackSharp.Core.Interop.Linux.LinuxErrorCodes;
using Win32ErrorCodes = BlackSharp.Core.Interop.Windows.Win32ErrorCodes;

namespace BlackSharp.Hardware.GPU.Tests.Hardware
{
    /// <summary>
    /// Verifies GPU sensor publication, fan-control restrictions and reader disposal.
    /// </summary>
    [TestClass]
    public sealed partial class GPUHardwareTests
    {
        #region Public

        /// <summary>
        /// Verifies the maximum memory-chip temperature replaces the supplied aggregate.
        /// </summary>
        [TestMethod]
        public void NvidiaMemoryTemperatureUsesHottestChip()
        {
            // Arrange
            var snapshot = new GPULiveSensorSnapshot { MemoryTemperature = 35.0, MemoryJunctionTemperature = 52.0 };

            snapshot.SetMemoryTemperatureSensor("NvidiaMemoryA0Front", "GPU Memory A0 Temperature", 38.0);
            snapshot.SetMemoryTemperatureSensor("NvidiaMemoryB0Front", "GPU Memory B0 Temperature", 43.0);

            // Act
            var hardware = CreateHardware(CreateIdentityWithoutPciAddress(), new ScriptedReader(snapshot), new SensorLifecycleOptions());

            // Assert
            AssertSensor(hardware.Sensors, "GPU Memory"               , SensorType.Temperature, 43.0);
            AssertSensor(hardware.Sensors, "GPU Memory Junction"      , SensorType.Temperature, 52.0);
            AssertSensor(hardware.Sensors, "GPU Memory A0 Temperature", SensorType.Temperature, 38.0);
            AssertSensor(hardware.Sensors, "GPU Memory B0 Temperature", SensorType.Temperature, 43.0);
        }

        /// <summary>
        /// Verifies that a contended NVIDIA read preserves the previous channels.
        /// Checks that current fallback readings still take precedence over retained aggregates.
        /// </summary>
        [TestMethod]
        public void NvidiaTemperatureContentionPreservesOnlyDeferredSamples()
        {
            // Arrange
            var access   = new DeferredNvidiaTemperatureAccess();
            var identity = CreateIdentityWithoutPciAddress();
            var fallback = new ScriptedReader(new GPULiveSensorSnapshot { CoreTemperature = 50.0 });

            var reader   = new CompositeGPUSensorReader(
                new NvidiaGpuThermalRegisterReader(identity, access),
                new NvidiaGpuMemoryTemperatureReader(identity, access),
                fallback);

            using var hardware = CreateHardware(identity, reader, new SensorLifecycleOptions { MissingValueRemovalThreshold = 3 });

            // Act
            access.Result     = NvidiaGpuTemperatureReadResult.Skipped;
            fallback.Snapshot = new GPULiveSensorSnapshot { CoreTemperature = 51.0, HotSpotTemperature = 45.0, MemoryTemperature = 40.0 };
            hardware.Refresh();

            // Assert
            AssertSensor(hardware.Sensors, "GPU Core"                 , SensorType.Temperature, 51.0);
            AssertSensor(hardware.Sensors, "GPU Hot Spot"             , SensorType.Temperature, 45.0);
            AssertSensor(hardware.Sensors, "GPU Memory"               , SensorType.Temperature, 40.0);
            AssertSensor(hardware.Sensors, "GPU Hot Spot Sensor 1"    , SensorType.Temperature, 78.0);
            AssertSensor(hardware.Sensors, "GPU Memory A0 Temperature", SensorType.Temperature, 72.0);

            // Act
            fallback.Snapshot = new GPULiveSensorSnapshot { CoreTemperature = 52.0 };
            hardware.Refresh();

            // Assert
            AssertSensor(hardware.Sensors, "GPU Hot Spot", SensorType.Temperature, 78.0);
            AssertSensor(hardware.Sensors, "GPU Memory"  , SensorType.Temperature, 72.0);

            // Act
            access.Result = NvidiaGpuTemperatureReadResult.Unavailable;
            hardware.Refresh();

            // The composite reader backs off for one refresh after a genuine failure.
            hardware.Refresh();

            access.Result = NvidiaGpuTemperatureReadResult.Skipped;
            hardware.Refresh();
            hardware.Refresh();

            // Assert
            Assert.IsNull(hardware.Sensors.Single(sensor => sensor.Name == "GPU Hot Spot Sensor 1"    ).Value);
            Assert.IsNull(hardware.Sensors.Single(sensor => sensor.Name == "GPU Memory A0 Temperature").Value);

            // Act
            access.Result = NvidiaGpuTemperatureReadResult.Unavailable;
            hardware.Refresh();

            // Assert
            Assert.IsFalse(hardware.Sensors.Any(sensor => sensor.Name == "GPU Hot Spot Sensor 1"    ));
            Assert.IsFalse(hardware.Sensors.Any(sensor => sensor.Name == "GPU Memory A0 Temperature"));
        }

        /// <summary>
        /// Verifies that a timeout before the native I/O request skips the temperature sample.
        /// </summary>
        [TestMethod]
        public void NvidiaTemperatureFailureDistinguishesAccessTimeoutFromIoctlFailure()
        {
            // Arrange
            int timeout = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                ? Win32ErrorCodes.Timeout
                : LinuxErrorCodes.TimedOut;

            var accessTimeout     = new DriverIoctlFailure(1, timeout, 0, 0, 0);
            var transportTimeout  = new DriverIoctlFailure(1, timeout, 32, 32, 0);
            var invalidResponse   = new DriverIoctlFailure(1, timeout, 0, 0, 0, isInvalidResponse: true);

            // Act and assert
            Assert.AreEqual(NvidiaGpuTemperatureReadResult.Skipped    , DriverNvidiaGpuTemperatureFailure.Classify(accessTimeout));
            Assert.AreEqual(NvidiaGpuTemperatureReadResult.Unavailable, DriverNvidiaGpuTemperatureFailure.Classify(transportTimeout));
            Assert.AreEqual(NvidiaGpuTemperatureReadResult.Unavailable, DriverNvidiaGpuTemperatureFailure.Classify(invalidResponse));
            Assert.AreEqual(NvidiaGpuTemperatureReadResult.Unavailable, DriverNvidiaGpuTemperatureFailure.Classify(null));
        }

        /// <summary>
        /// Verifies distinct NVIDIA power limits and power-policy domains.
        /// </summary>
        [TestMethod]
        public void NvidiaPowerPolicyDomainsKeepDistinctSensors()
        {
            // Arrange
            var snapshot = new GPULiveSensorSnapshot
            {
                BoardPower        = 280.0,
                PowerLimit        = 55.0,
                DefaultPowerLimit = 200.0,
                MaximumPowerLimit = 220.0,
            };

            snapshot.PowerPolicySensors.Add(new GPUPowerPolicySensorSnapshot(NvidiaGpuPowerPolicyDomain.BoardPower1      , SensorType.Power, 140.0));
            snapshot.PowerPolicySensors.Add(new GPUPowerPolicySensorSnapshot(NvidiaGpuPowerPolicyDomain.BoardPower2      , SensorType.Power, 135.0));
            snapshot.PowerPolicySensors.Add(new GPUPowerPolicySensorSnapshot(NvidiaGpuPowerPolicyDomain.BoardInputCurrent, SensorType.Current, 18.0));
            snapshot.PowerPolicySensors.Add(new GPUPowerPolicySensorSnapshot(NvidiaGpuPowerPolicyDomain.MsvddCurrent     , SensorType.Current, 33.0));
            snapshot.PowerPolicySensors.Add(new GPUPowerPolicySensorSnapshot(NvidiaGpuPowerPolicyDomain.NvvddCurrent     , SensorType.Current, 42.0));
            snapshot.PowerPolicySensors.Add(new GPUPowerPolicySensorSnapshot(15, SensorType.Power, 20.0));

            // Act
            var hardware = CreateHardware(CreateIdentityWithoutPciAddress(), new ScriptedReader(snapshot), new SensorLifecycleOptions());

            // Assert
            AssertSensor(hardware.Sensors, "GPU Board"                                  , SensorType.Power  , 280.0);
            AssertSensor(hardware.Sensors, "GPU Board Power 1"                          , SensorType.Power  , 140.0);
            AssertSensor(hardware.Sensors, "GPU Board Power 2"                          , SensorType.Power  , 135.0);
            AssertSensor(hardware.Sensors, "GPU Board Input Current"                    , SensorType.Current,  18.0);
            AssertSensor(hardware.Sensors, "GPU MSVDD Current"                          , SensorType.Current,  33.0);
            AssertSensor(hardware.Sensors, "GPU NVVDD Current"                          , SensorType.Current,  42.0);
            AssertSensor(hardware.Sensors, "GPU Power Limit (active)"                   , SensorType.Power  ,  55.0);
            AssertSensor(hardware.Sensors, "GPU Power Limit (default)"                  , SensorType.Power  , 200.0);
            AssertSensor(hardware.Sensors, "GPU Power Limit (maximum configurable)"     , SensorType.Power  , 220.0);
            AssertSensor(hardware.Sensors, "GPU Power Policy 15"                        , SensorType.Power  ,  20.0);
        }

        /// <summary>
        /// Verifies that GPU telemetry publishes sensors for repeated and unknown rails.
        /// </summary>
        [TestMethod]
        public void NvidiaPowerRailsPublishEachChannelAndQuantity()
        {
            // Arrange
            var snapshot = new GPULiveSensorSnapshot();
            snapshot.PowerRails.Add(new GPUPowerRailSnapshot(2 , 246, true , true , false, 80.0, null, null));
            snapshot.PowerRails.Add(new GPUPowerRailSnapshot(3 , 246, true , false, false, 75.0, null, null));
            snapshot.PowerRails.Add(new GPUPowerRailSnapshot(7 , 218, false, false, false, 36.0, 3.0 , 12.0));
            snapshot.PowerRails.Add(new GPUPowerRailSnapshot(17, 219, false, false, false, null, 1.2 , null));

            // Act
            var hardware = CreateHardware(CreateIdentityWithoutPciAddress(), new ScriptedReader(snapshot), new SensorLifecycleOptions());

            // Assert
            AssertSensor(hardware.Sensors, "GPU Core (NVVDD) Input Power (channel 2) (sum)", SensorType.Power  , 80.0);
            AssertSensor(hardware.Sensors, "GPU Core (NVVDD) Input Power (channel 3)"      , SensorType.Power  , 75.0);
            AssertSensor(hardware.Sensors, "GPU 12VHPWR Input Power"                       , SensorType.Power  , 36.0);
            AssertSensor(hardware.Sensors, "GPU 12VHPWR Input Current"                     , SensorType.Current, 3.0);
            AssertSensor(hardware.Sensors, "GPU 12VHPWR Input Voltage"                     , SensorType.Voltage, 12.0);
            AssertSensor(hardware.Sensors, "GPU Rail 0xDB Channel 17 Current"              , SensorType.Current, 1.2);

            Assert.AreEqual(6, hardware.Sensors.Select(sensor => sensor.ID).Distinct().Count());
        }

        /// <summary>
        /// Verifies the aggregate hot-spot sensor uses the highest individual probe temperature.
        /// </summary>
        [TestMethod]
        public void HotSpotTemperatureUsesHottestProbe()
        {
            // Arrange
            var snapshot = new GPULiveSensorSnapshot { HotSpotTemperature = 55.0 };

            snapshot.SetHotSpotTemperatureSensor(0, 72.0);
            snapshot.SetHotSpotTemperatureSensor(1, 78.0);

            snapshot.HotSpotTemperature = 55.0;

            // Act
            var hardware = CreateHardware(CreateIdentityWithoutPciAddress(), new ScriptedReader(snapshot), new SensorLifecycleOptions());

            // Assert
            AssertSensor(hardware.Sensors, "GPU Hot Spot"         , SensorType.Temperature, 78.0);
            AssertSensor(hardware.Sensors, "GPU Hot Spot Sensor 1", SensorType.Temperature, 72.0);
            AssertSensor(hardware.Sensors, "GPU Hot Spot Sensor 2", SensorType.Temperature, 78.0);
        }

        /// <summary>
        /// Verifies telemetry sensors with GPU metadata.
        /// Checks report fields plus rejection of foreign fan-control requests.
        /// </summary>
        [TestMethod]
        public void HardwarePublishesTelemetryAndReportWithInjectedReader()
        {
            // Arrange and act
            var hardware = CreateHardware(CreateIdentity(), new ScriptedReader(CreateFullTelemetrySnapshot()), new SensorLifecycleOptions { MissingValueRemovalThreshold = 2 });

            // Assert
            Assert.AreEqual(HardwareType.GPU                         , hardware.HardwareType     );
            Assert.AreEqual("Intel"                                  , hardware.Manufacturer     );
            Assert.AreEqual("Intel Arc A770 Graphics Limited Edition", hardware.Name             );
            Assert.AreEqual("Intel Arc A770 Graphics Limited Edition", hardware.Model            );
            Assert.AreEqual(string.Empty                             , hardware.SerialNumber     );
            Assert.AreEqual(0                                        , hardware.Information.Count);
            Assert.AreEqual(0                                        , hardware.SubHardware.Count);
            Assert.AreEqual(0                                        , hardware.Controls.Count   );

            StringAssert.Contains(hardware.ID, "VEN_8086&DEV_56A0");
            StringAssert.Contains(hardware.ID, "0000_03_00_0"     );

            Assert.IsTrue(hardware.LastRefreshSucceeded);
            Assert.IsTrue(hardware.LastRefreshUtc.HasValue);

            // Act
            var report = hardware.GetReport();

            // Assert
            StringAssert.Contains(report, "Name: Intel Arc A770 Graphics Limited Edition");
            StringAssert.Contains(report, "Manufacturer: Intel"                          );
            StringAssert.Contains(report, "PCI Address: 0000:03:00.0"                    );
            StringAssert.Contains(report, "Adapter Match: None"                          );

            AssertSensor(hardware.Sensors, "GPU Core"                 , SensorType.Temperature, 61.5  );
            AssertSensor(hardware.Sensors, "GPU Hot Spot Sensor 2"    , SensorType.Temperature, 86.0  );
            AssertSensor(hardware.Sensors, "GPU Fan 2"                , SensorType.Fan        , 1250.0);
            AssertSensor(hardware.Sensors, "GPU Fan 2 Duty"           , SensorType.Level      , 42.0  );
            AssertSensor(hardware.Sensors, "GPU VRAM VRM"             , SensorType.Temperature, 71.0  );
            AssertSensor(hardware.Sensors, "GPU Memory A0 Temperature", SensorType.Temperature, 73.0  );
            AssertSensor(hardware.Sensors, "PCIe Link Status"         , SensorType.Other      , 2.0   );
            AssertSensor(hardware.Sensors, "GPU PSU Fan Fault"        , SensorType.Other      , 1.0   );

            AssertSensor(hardware.Sensors, "GPU Core"                     , SensorType.Clock, 2_400_000_000.0, "Hz");
            AssertSensor(hardware.Sensors, "GPU Memory"                   , SensorType.Clock, 2_000_000_000.0, "Hz");
            AssertSensor(hardware.Sensors, "GPU Shader"                   , SensorType.Clock, 2_300_000_000.0, "Hz");
            AssertSensor(hardware.Sensors, "GPU Video"                    , SensorType.Clock, 1_200_000_000.0, "Hz");
            AssertSensor(hardware.Sensors, "GPU SoC"                      , SensorType.Clock, 1_100_000_000.0, "Hz");
            AssertSensor(hardware.Sensors, "GPU Clock (measured)"         , SensorType.Clock, 2_395_000_000.0, "Hz");
            AssertSensor(hardware.Sensors, "GPU Memory Clock (measured)"  , SensorType.Clock, 1_998_000_000.0, "Hz");
            AssertSensor(hardware.Sensors, "GPU Crossbar Clock (measured)", SensorType.Clock, 1_800_000_000.0, "Hz");

            AssertSensor(hardware.Sensors, "Dedicated Memory Used", SensorType.Data, 6_144_000_000.0, "B");
            AssertSensor(hardware.Sensors, "Shared Memory Used"   , SensorType.Data, 1_024_000_000.0, "B");

            AssertSensor(hardware.Sensors, "GPU Memory Read"     , SensorType.Throughput,    123_000_000.0, "B/s");
            AssertSensor(hardware.Sensors, "GPU Memory Write"    , SensorType.Throughput,     45_000_000.0, "B/s");
            AssertSensor(hardware.Sensors, "GPU Memory Bandwidth", SensorType.Throughput,    168_000_000.0, "B/s");
            AssertSensor(hardware.Sensors, "PCIe RX"             , SensorType.Throughput,     12_000_000.0, "B/s");
            AssertSensor(hardware.Sensors, "PCIe TX"             , SensorType.Throughput,     13_000_000.0, "B/s");
            AssertSensor(hardware.Sensors, "PCIe Link Bandwidth" , SensorType.Throughput, 15_753_000_000.0, "B/s");

            // Check voltage, current and power readings for every connector pin.
            for (int pin = 1; pin <= 6; pin++)
            {
                AssertSensor(hardware.Sensors, "GPU 12VHPWR Pin " + pin + " Voltage", SensorType.Voltage, 12.1);
                AssertSensor(hardware.Sensors, "GPU 12VHPWR Pin " + pin + " Current", SensorType.Current, pin);
                AssertSensor(hardware.Sensors, "GPU 12VHPWR Pin " + pin + " Power", SensorType.Power, 12.1 * pin);
            }

            AssertSensor(hardware.Sensors, "GPU 12VHPWR Connector Total Power", SensorType.Power, 254.1);

            Assert.IsTrue(hardware.Sensors.Count >= 40);

            // Act and assert
            Assert.IsFalse(((IFanControlController)hardware).TrySetManualFanDutyPercent(new ForeignFanControl(), 50));
            Assert.IsFalse(((IFanControlController)hardware).TrySetFanControlMode(new ForeignFanControl(), FanControlMode.Automatic));
            Assert.IsFalse(((IFanControlController)hardware).TrySetAutomaticFanControl(new ForeignFanControl()));
        }

        /// <summary>
        /// Verifies failed reads remove missing sensors at the configured threshold.
        /// Checks that repeated disposal calls the reader's disposal method once.
        /// </summary>
        [TestMethod]
        public void HardwareHandlesReaderFailuresSensorLifecycleAndDispose()
        {
            // Arrange
            var reader = new ThrowingReader(new GPULiveSensorSnapshot { CoreTemperature = 50.0, });

            // Act
            var hardware = CreateHardware(
                CreateIdentityWithoutPciAddress(),
                reader,
                new SensorLifecycleOptions { MissingValueRemovalThreshold = 2 });

            // Assert
            Assert.AreEqual("PCI GPU 0x10DE:0x2D04", hardware.Name);

            StringAssert.Contains(hardware.ID, "PCI_VEN_10DE_DEV_2D04_SUBSYS_00000000");

            AssertSensor(hardware.Sensors, "GPU Core", SensorType.Temperature, 50.0);

            // Arrange
            reader.ThrowOnRead = true;

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsFalse(hardware.LastRefreshSucceeded);

            var sensor = hardware.Sensors.Single(item => item.Name == "GPU Core");

            Assert.IsFalse(sensor.Value.HasValue);

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsFalse(hardware.Sensors.Any(item => item.Name == "GPU Core"));

            // Act
            hardware.Dispose();
            hardware.Dispose();

            // Arrange
            var readsAfterDispose = reader.ReadCount;

            // Act
            hardware.Refresh();

            hardware.RefreshFanControls();

            // Assert
            Assert.AreEqual(readsAfterDispose, reader.ReadCount   );
            Assert.AreEqual(1                , reader.DisposeCount);
        }

        /// <summary>
        /// Verifies null identifier normalization with restricted controls.
        /// Checks supported modes for writable controls.
        /// </summary>
        [TestMethod]
        public void FanControlChannel_ConstructorNormalizesModes()
        {
            // Arrange and act
            var restricted = new GPUFanControlChannel(
                null,
                2,
                99u,
                "GPU/Control/Fan/2",
                "Fan 3",
                null,
                true,
                true,
                true,
                null);

            var writable = new GPUFanControlChannel(
                "Source",
                0,
                1u,
                "GPU/Control/Fan/0",
                "Fan",
                "GPU/Sensor/Fan",
                true,
                true,
                false,
                "note");

            // Assert
            Assert.IsFalse(restricted.CanWrite);

            Assert.IsTrue(restricted.IsWriteRestricted);

            Assert.AreEqual(string.Empty, restricted.SourceKey           );
            Assert.AreEqual(string.Empty, restricted.SensorID            );
            Assert.AreEqual(0           , restricted.SupportedModes.Count);

            Assert.IsTrue(writable.CanWrite);
            Assert.IsTrue(writable.CanSetManualDuty);
            Assert.IsTrue(writable.CanSetAutomaticMode);

            Assert.IsFalse(writable.CanSetCurvePoints);
            Assert.IsFalse(writable.CanSetConfiguration);

            CollectionAssert.AreEqual(
                new[] { FanControlMode.ManualDuty, FanControlMode.Automatic },
                writable.SupportedModes.ToArray());
        }

        /// <summary>
        /// Verifies independent provider/lifecycle-option copies.
        /// Checks the default removal threshold when the source lifecycle options are null.
        /// </summary>
        [TestMethod]
        public void Clone_ProviderOptionsCopiesSensorLifecycle()
        {
            // Arrange
            var options = new GPUHardwareProviderOptions
            {
                IncludeUnknownDatabaseDevices = false,
                EnableFanControlWrites        = true,
                MaximumAdapters               = 3,
                SensorLifecycleOptions        = new SensorLifecycleOptions
                {
                    MissingValueRemovalThreshold = 4,
                },

                LinuxSysfsRoot                 = "/test/sys",
            };

            // Act
            var clone = options.Clone();

            // Assert
            Assert.AreNotSame(options                       , clone                       );
            Assert.AreNotSame(options.SensorLifecycleOptions, clone.SensorLifecycleOptions);

            Assert.IsFalse(clone.IncludeUnknownDatabaseDevices);

            Assert.IsTrue(clone.EnableFanControlWrites);

            Assert.AreEqual(3, clone.MaximumAdapters                                    );
            Assert.AreEqual(4, clone.SensorLifecycleOptions.MissingValueRemovalThreshold);

            // Arrange
            options.SensorLifecycleOptions = null;
            // Act
            clone                          = options.Clone();

            // Assert
            Assert.IsNotNull(clone.SensorLifecycleOptions);

            Assert.AreEqual(
                new SensorLifecycleOptions().MissingValueRemovalThreshold,
                clone.SensorLifecycleOptions.MissingValueRemovalThreshold);

            Assert.AreEqual("/test/sys", clone.LinuxSysfsRoot);
        }

        #endregion

        #region Private

        /// <summary>
        /// Constructs GPU hardware with the supplied identity, reader and lifecycle options.
        /// </summary>
        /// <param name="identity">The GPU identity passed to the constructor.</param>
        /// <param name="reader">The reader supplying GPU telemetry.</param>
        /// <param name="lifecycleOptions">The settings for missing sensor readings.</param>
        /// <returns>A new hardware instance.</returns>
        private static GPUHardware CreateHardware(
            GPUDeviceIdentity identity,
            IGPUSensorReader reader,
            SensorLifecycleOptions lifecycleOptions)
        {
            return new GPUHardware(identity, null, reader, false, lifecycleOptions);
        }

        /// <summary>
        /// Creates an Intel Arc A770 identity with PCI and registry metadata.
        /// </summary>
        /// <returns>The synthetic Intel GPU identity.</returns>
        private static GPUDeviceIdentity CreateIdentity()
        {
            return new GPUDeviceIdentity(
                0,
                0x8086,
                0x56A0,
                null,
                null,
                null,
                new GPUPciAddress(0, 3, 0, 0),
                @"PCI\VEN_8086&DEV_56A0&SUBSYS_00000000&REV_08",
                "Intel Arc",
                "Intel Arc A770",
                "Intel",
                "igdkmdnd64",
                "{4d36e968-e325-11ce-bfc1-08002be10318}\\0007",
                "PCI bus 3, device 0, function 0",
                "ACPI(_SB_)#ACPI(PCI0)#PCI(0300)",
                @"\Device\NTPNP_PCI0007",
                new GPURegistryData
                {
                    AdapterString   = "Intel Arc A770 Graphics",
                    MemorySizeBytes = 16ul * 1024ul * 1024ul * 1024ul,
                });
        }

        /// <summary>
        /// Creates a NVIDIA identity with no PCI address.
        /// </summary>
        /// <returns>A new identity with an unspecified PCI address.</returns>
        private static GPUDeviceIdentity CreateIdentityWithoutPciAddress()
        {
            return new GPUDeviceIdentity(
                1,
                0x10DE,
                0x2D04,
                null,
                null,
                null,
                null,
                @"PCI\VEN_10DE&DEV_2D04&SUBSYS_00000000&REV_A1",
                string.Empty,
                string.Empty,
                "NVIDIA",
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                new GPURegistryData());
        }

        /// <summary>
        /// Creates a snapshot containing GPU readings plus per-channel telemetry.
        /// </summary>
        /// <returns>A populated GPU telemetry snapshot.</returns>
        private static GPULiveSensorSnapshot CreateFullTelemetrySnapshot()
        {
            var snapshot = new GPULiveSensorSnapshot
            {
                DeviceName                        = "Intel Arc A770 Graphics Limited Edition",
                CoreTemperature                   = 61.5,
                MemoryTemperature                 = 70.0,
                SocTemperature                    = 66.0,
                BoardTemperature                  = 58.0,
                VoltageRegulatorTemperature       = 72.0,
                MemoryVoltageRegulatorTemperature = 71.0,
                SocVoltageRegulatorTemperature    = 69.0,
                LiquidTemperature                 = 35.0,
                PlxTemperature                    = 55.0,
                PackagePower                      = 225.0,
                BoardPower                        = 240.0,
                CorePower                         = 190.0,
                SocPower                          = 25.0,
                CoreClock                         = 2400.0,
                MemoryClock                       = 2000.0,
                MeasuredCoreClock                 = 2395.0,
                MeasuredMemoryClock               = 1998.0,
                MeasuredCrossbarClock             = 1800.0,
                ShaderClock                       = 2300.0,
                VideoClock                        = 1200.0,
                SocClock                          = 1100.0,
                CoreVoltage                       = 1.05,
                MemoryVoltage                     = 1.35,
                SocVoltage                        = 0.95,
                CoreLoad                          = 65.0,
                MemoryLoad                        = 54.0,
                ThreeDLoad                        = 44.0,
                ComputeLoad                       = 12.0,
                CopyLoad                          = 3.0,
                VideoDecodeLoad                   = 5.0,
                VideoEncodeLoad                   = 7.0,
                DedicatedMemoryUsedMB             = 6144.0,
                SharedMemoryUsedMB                = 1024.0,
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
                PowerConnectorTotalPower          = 254.1,
                DeviceResetReasons                = 1.0,
                DeviceRepairStatus                = 2.0,
            };

            snapshot.SetFan(0, 1100.0, 35.0);
            snapshot.SetFan(1, 1250.0, 42.0);

            snapshot.SetHotSpotTemperatureSensor(0, 84.0);
            snapshot.SetHotSpotTemperatureSensor(1, 86.0);

            snapshot.SetMemoryTemperatureSensor("NvidiaMemoryA0Front", "GPU Memory A0 Temperature", 73.0);

            snapshot.SetPowerConnectorPin(0, 12.1, 1.0, 12.1);
            snapshot.SetPowerConnectorPin(1, 12.1, 2.0, 24.2);
            snapshot.SetPowerConnectorPin(2, 12.1, 3.0, 36.3);
            snapshot.SetPowerConnectorPin(3, 12.1, 4.0, 48.4);
            snapshot.SetPowerConnectorPin(4, 12.1, 5.0, 60.5);
            snapshot.SetPowerConnectorPin(5, 12.1, 6.0, 72.6);

            return snapshot;
        }

        /// <summary>
        /// Finds a sensor by name and type.
        /// </summary>
        /// <param name="sensors">The sensor collection to search.</param>
        /// <param name="name">The expected sensor name.</param>
        /// <param name="sensorType">The expected sensor category.</param>
        /// <param name="expectedValue">The expected numeric reading.</param>
        /// <param name="expectedUnit">The expected unit, or null to check the value alone.</param>
        private static void AssertSensor(
            IReadOnlyList<ISensor> sensors,
            string name,
            SensorType sensorType,
            double expectedValue,
            string expectedUnit = null)
        {
            var sensor = sensors.Single(item => item.Name == name && item.SensorType == sensorType);

            Assert.AreEqual(expectedValue, sensor.Value.Value, 0.0001);

            if (expectedUnit != null)
            {
                Assert.AreEqual(expectedUnit, sensor.Unit);
            }
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Exposes fixed metadata for a manually controlled fan.
        /// </summary>
        private sealed class ForeignFanControl : IFanControl
        {
            #region Properties

            /// <inheritdoc/>
            public string ID => "foreign";

            /// <inheritdoc/>
            public string Name => "Foreign";

            /// <inheritdoc/>
            public ControlType ControlType => ControlType.Fan;

            /// <inheritdoc/>
            public bool CanWrite => true;

            /// <inheritdoc/>
            public bool IsWriteRestricted => false;

            /// <inheritdoc/>
            public string WriteSafetyNote => string.Empty;

            /// <inheritdoc/>
            public string SensorID => string.Empty;

            /// <inheritdoc/>
            public double? CurrentDutyPercent => 50;

            /// <inheritdoc/>
            public double? ManualDutyPercent => null;

            /// <inheritdoc/>
            public FanControlMode CurrentMode => FanControlMode.ManualDuty;

            /// <inheritdoc/>
            public IReadOnlyList<FanControlMode> SupportedModes => new[] { FanControlMode.ManualDuty };

            /// <inheritdoc/>
            public bool CanSetManualDuty => true;

            /// <inheritdoc/>
            public bool CanSetAutomaticMode => false;

            /// <inheritdoc/>
            public bool CanSetCurvePoints => false;

            /// <inheritdoc/>
            public bool CanSetConfiguration => false;

            #endregion
        }

        /// <summary>
        /// Returns the supplied telemetry snapshot for each read.
        /// </summary>
        private sealed class ScriptedReader : IGPUSensorReader
        {
            #region Constructor

            /// <summary>
            /// Stores the snapshot returned by each read.
            /// </summary>
            /// <param name="snapshot">The snapshot to return; null is accepted.</param>
            public ScriptedReader(GPULiveSensorSnapshot snapshot)
            {
                Snapshot = snapshot;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets or sets the snapshot returned for every adapter index.
            /// </summary>
            public GPULiveSensorSnapshot Snapshot { get; set; }

            #endregion

            #region Public

            /// <summary>
            /// Returns the supplied snapshot.
            /// </summary>
            /// <param name="physicalAdapterIndex">The requested adapter index, which this fake ignores.</param>
            /// <returns>The snapshot supplied at construction, including null.</returns>
            public GPULiveSensorSnapshot Read(int physicalAdapterIndex)
            {
                return Snapshot;
            }

            #endregion
        }

        /// <summary>
        /// Supplies a synthetic NVIDIA sample or a configured read failure.
        /// </summary>
        private sealed class DeferredNvidiaTemperatureAccess : INvidiaGpuThermalRegisterAccess, INvidiaGpuMemoryTemperatureAccess
        {
            #region Properties

            /// <summary>
            /// Gets or sets the result returned by both requests.
            /// </summary>
            public NvidiaGpuTemperatureReadResult Result { get; set; } = NvidiaGpuTemperatureReadResult.Success;

            #endregion

            #region Public

            /// <inheritdoc/>
            public NvidiaGpuTemperatureReadResult ReadThermalRegisters(GPUPciAddress pciAddress, out NvidiaGpuThermalRegisterValues values)
            {
                values = new NvidiaGpuThermalRegisterValues(0x40004E00, 0, 0, 0, 0, 0);

                return Result;
            }

            /// <inheritdoc/>
            public NvidiaGpuTemperatureReadResult ReadMemoryTemperatures(GPUPciAddress pciAddress, out NvidiaGpuMemoryTemperatureValues values)
            {
                values = new NvidiaGpuMemoryTemperatureValues(0, 1, new[] { 72 });

                return Result;
            }

            #endregion
        }

        /// <summary>
        /// Counts read/dispose calls with optional synthetic read failures.
        /// </summary>
        private sealed class ThrowingReader : IGPUSensorReader, IDisposable
        {
            #region Constructor

            /// <summary>
            /// Stores the snapshot returned when read failures are disabled.
            /// </summary>
            /// <param name="initialSnapshot">The snapshot to return; null is accepted.</param>
            public ThrowingReader(GPULiveSensorSnapshot initialSnapshot)
            {
                _initialSnapshot = initialSnapshot;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the snapshot returned by successful reads.
            /// </summary>
            private readonly GPULiveSensorSnapshot _initialSnapshot;

            #endregion

            #region Properties

            /// <summary>
            /// Gets the number of calls to <see cref="Dispose"/>.
            /// </summary>
            public int DisposeCount { get; private set; }

            /// <summary>
            /// Gets the number of attempted reads.
            /// </summary>
            public int ReadCount { get; private set; }

            /// <summary>
            /// Gets or sets whether each read throws after incrementing its call count.
            /// </summary>
            public bool ThrowOnRead { get; set; }

            #endregion

            #region Public

            /// <summary>
            /// Increments the disposal count.
            /// </summary>
            public void Dispose()
            {
                ++DisposeCount;
            }

            /// <summary>
            /// Increments the read count, then returns the initial snapshot or throws.
            /// </summary>
            /// <param name="physicalAdapterIndex">The requested adapter index, which this fake ignores.</param>
            /// <returns>The supplied snapshot when <see cref="ThrowOnRead"/> is false, including null.</returns>
            /// <exception cref="InvalidOperationException"><see cref="ThrowOnRead"/> is true.</exception>
            public GPULiveSensorSnapshot Read(int physicalAdapterIndex)
            {
                ++ReadCount;

                if (ThrowOnRead)
                {
                    throw new InvalidOperationException("Synthetic reader failure.");
                }

                return _initialSnapshot;
            }

            #endregion
        }

        #endregion
    }
}
