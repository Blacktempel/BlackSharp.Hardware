// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Intel;
using BlackSharp.Hardware.GPU.Interop.Intel.Enums;
using BlackSharp.Hardware.GPU.Interop.Intel.Structures;
using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Sensors.Intel;

namespace BlackSharp.Hardware.GPU.Tests.Sensors.Intel
{
    /// <summary>
    /// Verifies Intel GPU telemetry through deterministic native API boundaries.
    /// </summary>
    [TestClass]
    public sealed class IntelGPUSensorReaderTests
    {
        #region Public

        /// <summary>
        /// Verifies Intel Control telemetry, counters, frequency domains, and fan data.
        /// </summary>
        [TestMethod]
        public void ControlReaderProcessesCompleteTelemetrySnapshot()
        {
            // Arrange
            var api    = new ScriptedIntelGpuControlApi();
            var reader = new IntelGPUSensorReader(CreateIdentity(), api);

            // Act
            var first  = reader.Read(0);
            var second = reader.Read(0);

            // Assert
            Assert.AreEqual("Scripted Intel GPU", second.DeviceName       );
            Assert.AreEqual(65.0                , second.CoreTemperature  );
            Assert.AreEqual(76.0                , second.MemoryTemperature);
            Assert.AreEqual(1500.0              , second.CoreClock        );
            Assert.AreEqual(2000.0              , second.MemoryClock      );
            Assert.AreEqual(800.0               , second.VideoClock       );
            Assert.AreEqual(1.05                , second.CoreVoltage      );
            Assert.AreEqual(1.2                 , second.MemoryVoltage    );
            Assert.AreEqual(20.0                , second.CorePower        );
            Assert.AreEqual(30.0                , second.BoardPower       );
            Assert.AreEqual(50.0                , second.CoreLoad         );
            Assert.AreEqual(25.0                , second.ComputeLoad      );
            Assert.AreEqual(10.0, second.VideoDecodeLoad.Value, 0.000001);

            Assert.IsNotEmpty(first.Fans);

            Assert.AreEqual(1600.0, second.Fans[0].Rpm );
            Assert.AreEqual(45.0  , second.Fans[0].Duty);
        }

        /// <summary>
        /// Verifies unsupported Intel Control data and unavailable adapters remain absent.
        /// </summary>
        [TestMethod]
        public void ControlReaderRejectsUnavailableAndInvalidTelemetry()
        {
            // Arrange
            var unavailable = new ScriptedIntelGpuControlApi { Available = false };

            // Act and assert
            Assert.IsFalse(new IntelGPUSensorReader(CreateIdentity(), unavailable).Read(0).HasAnyValue);

            var invalid = new ScriptedIntelGpuControlApi { InvalidTelemetry = true };
            var reader  = new IntelGPUSensorReader(CreateIdentity(), invalid);

            Assert.IsFalse(reader.Read(0).HasAnyValue);
            Assert.IsFalse(reader.Read(0).HasAnyValue);

            Assert.ThrowsExactly<ArgumentNullException>(() => new IntelGPUSensorReader(null, invalid));
            Assert.ThrowsExactly<ArgumentNullException>(() => new IntelGPUSensorReader(CreateIdentity(), null));
        }

        /// <summary>
        /// Verifies adapter selection for matching and different Windows LUIDs with the same PCI identity.
        /// </summary>
        [TestMethod]
        public void ControlReaderRequiresMatchingWindowsLuid()
        {
            // Arrange
            var identity = CreateIdentity();

            identity.WindowsAdapter = new WindowsGPUAdapterIdentity(0x1234567800000042UL, 0);

            var matching    = new ScriptedIntelGpuControlApi { AdapterLuid = 0x1234567800000042UL };
            var conflicting = new ScriptedIntelGpuControlApi { AdapterLuid = 0x8765432100000042UL };

            // Act
            var accepted = new IntelGPUSensorReader(identity, matching   ).Read(0);
            var rejected = new IntelGPUSensorReader(identity, conflicting).Read(0);

            // Assert
            Assert.IsTrue(accepted.HasAnyValue);
            Assert.IsFalse(rejected.HasAnyValue);
        }

        /// <summary>
        /// Verifies Intel system-management sensors and their counter deltas.
        /// </summary>
        [TestMethod]
        public void SystemManagementReaderProcessesCompleteTelemetrySnapshot()
        {
            // Arrange
            var api    = new ScriptedIntelGpuSystemManagementApi();
            var reader = new IntelGpuSystemManagementSensorReader(CreateIdentity(), api);

            // Act
            reader.Read(0);
            var snapshot = reader.Read(0);

            // Assert
            Assert.AreEqual(63.0    , snapshot.CoreTemperature            );
            Assert.AreEqual(72.0    , snapshot.MemoryTemperature          );
            Assert.AreEqual(55.0    , snapshot.BoardTemperature           );
            Assert.AreEqual(68.0    , snapshot.VoltageRegulatorTemperature);
            Assert.AreEqual(1400.0  , snapshot.CoreClock                  );
            Assert.AreEqual(7000.0  , snapshot.MemoryClock                );
            Assert.AreEqual(750.0   , snapshot.VideoClock                 );
            Assert.AreEqual(0.95    , snapshot.CoreVoltage                );
            Assert.AreEqual(1.1     , snapshot.MemoryVoltage              );
            Assert.AreEqual(8.388608, snapshot.DedicatedMemoryUsedMB      );
            Assert.AreEqual(50.0    , snapshot.MemoryLoad                 );

            Assert.IsTrue(snapshot.MemoryBandwidthMBPerSecond > 0);

            Assert.AreEqual(5.0                                                       , snapshot.PackagePower            );
            Assert.AreEqual(42.0                                                      , snapshot.PowerSupplyTemperature  );
            Assert.AreEqual(2.5                                                       , snapshot.PowerSupplyCurrent      );
            Assert.AreEqual(1.0                                                       , snapshot.PowerSupplyFanFault     );
            Assert.AreEqual((double)IntelSystemManagementPowerSupplyVoltageStatus.Over, snapshot.PowerSupplyVoltageStatus);
            Assert.AreEqual(16.0                                                      , snapshot.PciLinkWidth            );
            Assert.AreEqual((double)IntelSystemManagementPciLinkStatus.QualityIssues  , snapshot.PciLinkStatus           );
            Assert.AreEqual(3.0                                                       , snapshot.DeviceResetReasons      );
            Assert.AreEqual((double)IntelSystemManagementRepairStatus.Performed       , snapshot.DeviceRepairStatus      );

            Assert.IsNotEmpty(snapshot.Fans);

            Assert.IsTrue(snapshot.CoreLoad.HasValue);
            Assert.IsTrue(snapshot.ComputeLoad.HasValue);
            Assert.IsTrue(snapshot.CopyLoad.HasValue);
            Assert.IsTrue(snapshot.VideoDecodeLoad.HasValue);
        }

        /// <summary>
        /// Verifies unavailable and invalid system-management samples are ignored.
        /// </summary>
        [TestMethod]
        public void SystemManagementReaderRejectsUnavailableAndInvalidTelemetry()
        {
            // Arrange
            var unavailable = new ScriptedIntelGpuSystemManagementApi { Available = false };

            // Act and assert
            Assert.IsFalse(new IntelGpuSystemManagementSensorReader(CreateIdentity(), unavailable).Read(0).HasAnyValue);

            var invalid = new ScriptedIntelGpuSystemManagementApi { InvalidTelemetry = true };
            var reader  = new IntelGpuSystemManagementSensorReader(CreateIdentity(), invalid);

            Assert.IsFalse(reader.Read(0).HasAnyValue);
            Assert.IsFalse(reader.Read(0).HasAnyValue);

            Assert.ThrowsExactly<ArgumentNullException>(() => new IntelGpuSystemManagementSensorReader(null, invalid));
            Assert.ThrowsExactly<ArgumentNullException>(() => new IntelGpuSystemManagementSensorReader(CreateIdentity(), null));
        }

        /// <summary>
        /// Verifies that Sysman returns an empty snapshot for a handle with a different PCI domain.
        /// </summary>
        [TestMethod]
        public void SystemManagementReaderRejectsADeviceFromAnotherPCIDomain()
        {
            // Arrange
            var api    = new ScriptedIntelGpuSystemManagementApi();

            // Act
            var reader = new IntelGpuSystemManagementSensorReader(CreateIdentity(1), api);

            var snapshot = reader.Read(0);

            // Assert
            Assert.IsFalse(snapshot.HasAnyValue);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates the display identity used by the scripted Intel APIs.
        /// </summary>
        /// <param name="segment">The PCI domain of the display device.</param>
        /// <returns>The Intel display identity at bus 3, device 4, function 0.</returns>
        private static GPUDeviceIdentity CreateIdentity(ushort segment = 0)
        {
            return new GPUDeviceIdentity(
                0,
                0x8086,
                0x56A0,
                0x8086,
                0x1020,
                1,
                new GPUPciAddress(segment, 3, 4, 0),
                "PCI\\VEN_8086&DEV_56A0",
                "Scripted Intel GPU",
                "Scripted Intel GPU",
                "Intel",
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                new GPURegistryData());
        }

        private static IntelControlTelemetryItem Item(double value, IntelControlUnits units = IntelControlUnits.Unknown)
        {
            return new IntelControlTelemetryItem
            {
                Supported = true,
                Type      = IntelControlDataType.Double,
                Units     = units,
                Value     = new IntelControlTelemetryValue { Double = value },
            };
        }

        #endregion

        #region Nested Types

        sealed class ScriptedIntelGpuControlApi : IIntelGpuControlApi
        {
            #region Fields

            int _frequencyPropertyIndex;

            int _frequencyStateIndex;

            int _telemetryReadCount;

            #endregion

            #region Properties

            public bool Available { get; set; } = true;

            public bool InvalidTelemetry { get; set; }

            /// <summary>
            /// Gets or sets the Windows adapter LUID returned by the mock.
            /// </summary>
            public ulong? AdapterLuid { get; set; }

            #endregion

            #region Public

            public IntelControlDeviceHandle[] GetDeviceHandles()
            {
                return Available ? new IntelControlDeviceHandle[1] : Array.Empty<IntelControlDeviceHandle>();
            }

            /// <inheritdoc/>
            public bool TryGetDeviceProperties(IntelControlDeviceHandle handle, out IntelControlDeviceAdapterProperties properties, out ulong? luid)
            {
                luid = AdapterLuid;

                properties = new IntelControlDeviceAdapterProperties
                {
                    DeviceType           = IntelControlDeviceType.Graphics,
                    PciVendorID          = 0x8086,
                    PciDeviceID          = 0x56A0,
                    PciSubsystemVendorID = 0x8086,
                    PciSubsystemID       = 0x1020,
                    RevisionID           = 1,
                    Name                 = "Scripted Intel GPU",
                    AdapterBdf           = new IntelControlAdapterBdf { Bus = 3, Device = 4, Function = 0 },
                };

                return Available;
            }

            public bool TryGetFanHandles(IntelControlDeviceHandle handle, out IntelControlFanHandle[] fanHandles)
            {
                fanHandles = new IntelControlFanHandle[1];

                return fanHandles.Length > 0;
            }

            public bool TryGetFanState(IntelControlFanHandle handle, IntelControlFanSpeedUnits units, out int speed)
            {
                speed = units == IntelControlFanSpeedUnits.Rpm ? 1600 : 45;

                return !InvalidTelemetry;
            }

            public bool TryGetFrequencyHandles(IntelControlDeviceHandle handle, out IntelControlFrequencyHandle[] frequencyHandles)
            {
                frequencyHandles = new IntelControlFrequencyHandle[4];

                return frequencyHandles.Length > 0;
            }

            public bool TryGetFrequencyProperties(IntelControlFrequencyHandle handle, out IntelControlFrequencyProperties properties)
            {
                var domains = new[]
                {
                    IntelControlFrequencyDomain.Gpu,
                    IntelControlFrequencyDomain.Memory,
                    IntelControlFrequencyDomain.Media,
                    IntelControlFrequencyDomain.Gpu,
                };
                properties = new IntelControlFrequencyProperties { Type = domains[_frequencyPropertyIndex++ % domains.Length] };

                return _frequencyPropertyIndex != domains.Length;
            }

            public bool TryGetFrequencyState(IntelControlFrequencyHandle handle, out IntelControlFrequencyState state)
            {
                var values = new[] { 1500.0, 16000.0, 800.0 };
                state = new IntelControlFrequencyState { Actual = values[_frequencyStateIndex++ % values.Length] };

                return !InvalidTelemetry;
            }

            public bool TryGetTelemetry(IntelControlDeviceHandle handle, out IntelControlPowerTelemetry telemetry)
            {
                ++_telemetryReadCount;

                if (InvalidTelemetry)
                {
                    telemetry = new IntelControlPowerTelemetry();

                    return false;
                }

                double offset = _telemetryReadCount - 1;
                telemetry = new IntelControlPowerTelemetry
                {
                    TimeStamp                     = Item(10 + offset * 2, IntelControlUnits.TimeSeconds),
                    GpuEnergyCounter              = Item(100 + offset * 40, IntelControlUnits.EnergyJoules),
                    TotalCardEnergyCounter        = Item(200 + offset * 60, IntelControlUnits.EnergyJoules),
                    GlobalActivityCounter         = Item(2 + offset, IntelControlUnits.TimeSeconds),
                    RenderComputeActivityCounter  = Item(1 + offset * 0.5, IntelControlUnits.TimeSeconds),
                    MediaActivityCounter          = Item(0.5 + offset * 0.2, IntelControlUnits.TimeSeconds),
                    GpuCurrentTemperature         = Item(65, IntelControlUnits.TemperatureCelsius),
                    VramCurrentTemperature        = Item(76, IntelControlUnits.TemperatureCelsius),
                    GpuCurrentClockFrequency      = Item(1500, IntelControlUnits.FrequencyMHz),
                    GpuEffectiveClock             = Item(1450, IntelControlUnits.FrequencyMHz),
                    VramCurrentClockFrequency     = Item(2000, IntelControlUnits.FrequencyMHz),
                    VramCurrentEffectiveFrequency = Item(1900, IntelControlUnits.FrequencyMHz),
                    GpuVoltage                    = Item(1050, IntelControlUnits.VoltageMillivolts),
                    VramVoltage                   = Item(1.2, IntelControlUnits.VoltageVolts),
                    FanSpeed                      = new[] { Item(1550, IntelControlUnits.AngularSpeedRpm) },
                };

                return true;
            }

            #endregion
        }

        sealed class ScriptedIntelGpuSystemManagementApi : IIntelGpuSystemManagementApi
        {
            #region Fields

            readonly Dictionary<IntPtr, int> _bandwidthReads = new();

            readonly Dictionary<IntPtr, int> _engineReads    = new();

            readonly Dictionary<IntPtr, int> _powerReads     = new();

            #endregion

            #region Properties

            public bool Available { get; set; } = true;

            public bool InvalidTelemetry { get; set; }

            #endregion

            #region Public

            public IntPtr[] GetDeviceHandles() => Available ? new[] { new IntPtr(1), new IntPtr(2) } : Array.Empty<IntPtr>();

            public bool TryGetDeviceState(IntPtr device, out IntelSystemManagementDeviceState state)
            {
                state = InvalidTelemetry
                    ? new IntelSystemManagementDeviceState()
                    : new IntelSystemManagementDeviceState { ResetReasons = 3, Repaired = IntelSystemManagementRepairStatus.Performed };

                return !InvalidTelemetry;
            }

            public bool TryGetEngineActivity(IntPtr handle, out IntelSystemManagementEngineStats stats)
            {
                int read = Next(_engineReads, handle);
                stats = new IntelSystemManagementEngineStats
                {
                    ActiveTime = (ulong)(100 + read * 500),
                    Timestamp  = (ulong)(1000 + read * 1000),
                };

                return !InvalidTelemetry;
            }

            public bool TryGetEngineHandles(IntPtr device, out IntelSystemManagementEngineHandleInfo[] engineHandles)
            {
                var types = ((IntelSystemManagementEngineGroup[])Enum.GetValues(typeof(IntelSystemManagementEngineGroup))).Where(value => value != IntelSystemManagementEngineGroup.Unknown).ToArray();
                engineHandles = types.Select((type, index) => new IntelSystemManagementEngineHandleInfo(new IntPtr(100 + index), type)).ToArray();

                return engineHandles.Length > 0;
            }

            public bool TryGetFanHandles(IntPtr device, out IntPtr[] fanHandles)
            {
                fanHandles = new[] { new IntPtr(20) };

                return fanHandles.Length > 0;
            }

            public bool TryGetFanState(IntPtr handle, IntelSystemManagementFanSpeedUnits units, out int speed)
            {
                speed = units == IntelSystemManagementFanSpeedUnits.Rpm ? 1700 : 52;

                return !InvalidTelemetry;
            }

            public bool TryGetFirmwareHandles(IntPtr device, out IntPtr[] firmwareHandles)
            {
                firmwareHandles = new[] { new IntPtr(30) };

                return firmwareHandles.Length > 0;
            }

            public bool TryGetFirmwareProperties(IntPtr handle, out IntelSystemManagementFirmwareProperties properties)
            {
                properties = new IntelSystemManagementFirmwareProperties { Name = "GSC", Version = "1.0" };

                return !InvalidTelemetry;
            }

            public bool TryGetFrequencyHandles(IntPtr device, out IntelSystemManagementFrequencyHandleInfo[] frequencyHandles)
            {
                frequencyHandles = new[]
                {
                    new IntelSystemManagementFrequencyHandleInfo(new IntPtr(40), IntelSystemManagementFrequencyDomain.Gpu),
                    new IntelSystemManagementFrequencyHandleInfo(new IntPtr(41), IntelSystemManagementFrequencyDomain.Memory),
                    new IntelSystemManagementFrequencyHandleInfo(new IntPtr(42), IntelSystemManagementFrequencyDomain.Media),
                };

                return frequencyHandles.Length > 0;
            }

            public bool TryGetFrequencyState(IntPtr handle, out IntelSystemManagementFrequencyState state)
            {
                state = handle.ToInt64() switch
                {
                    40 => new IntelSystemManagementFrequencyState { Actual = 1400, CurrentVoltage = 0.95 },
                    41 => new IntelSystemManagementFrequencyState { Actual = 7000, CurrentVoltage = 1.1 },
                    _  => new IntelSystemManagementFrequencyState { Actual = 750 },
                };

                return !InvalidTelemetry;
            }

            public bool TryGetMemoryBandwidth(IntPtr handle, out IntelSystemManagementMemoryBandwidth bandwidth)
            {
                int read = Next(_bandwidthReads, handle);
                bandwidth = new IntelSystemManagementMemoryBandwidth
                {
                    ReadCounter  = (ulong)(100 + read * 100),
                    WriteCounter = (ulong)(200 + read * 100),
                    Timestamp    = (ulong)(1000000 + read * 1000000),
                };

                return !InvalidTelemetry;
            }

            public bool TryGetMemoryHandles(IntPtr device, out IntPtr[] memoryHandles)
            {
                memoryHandles = new[] { new IntPtr(50), new IntPtr(51) };

                return memoryHandles.Length > 0;
            }

            public bool TryGetMemoryState(IntPtr handle, out IntelSystemManagementMemoryState state)
            {
                state = new IntelSystemManagementMemoryState { Size = 8 * 1024 * 1024, Free = 4 * 1024 * 1024 };

                return !InvalidTelemetry;
            }

            public bool TryGetPciProperties(IntPtr device, out IntelSystemManagementPciProperties properties)
            {
                properties = new IntelSystemManagementPciProperties
                {
                    Address = device == new IntPtr(1)
                        ? new IntelSystemManagementPciAddress { Bus = 3, Device = 4, Function = 0 }
                        : new IntelSystemManagementPciAddress { Bus = 9, Device = 9, Function = 1 },
                };

                return Available;
            }

            public bool TryGetPciState(IntPtr device, out IntelSystemManagementPciState state)
            {
                state = new IntelSystemManagementPciState
                {
                    Speed  = new IntelSystemManagementPciSpeed { MaxBandwidth = 16000000000, Width = 16 },
                    Status = IntelSystemManagementPciLinkStatus.QualityIssues,
                };

                return !InvalidTelemetry;
            }

            public bool TryGetPowerEnergyCounter(IntPtr handle, out IntelSystemManagementPowerEnergyCounter counter)
            {
                int read = Next(_powerReads, handle);
                counter = new IntelSystemManagementPowerEnergyCounter
                {
                    Energy    = (ulong)(100 + read * 50),
                    Timestamp = (ulong)(100 + read * 10),
                };

                return !InvalidTelemetry;
            }

            public bool TryGetPowerHandles(IntPtr device, out IntPtr[] powerHandles)
            {
                powerHandles = new[] { new IntPtr(60) };

                return powerHandles.Length > 0;
            }

            public bool TryGetPsuHandles(IntPtr device, out IntPtr[] psuHandles)
            {
                psuHandles = new[] { new IntPtr(70) };

                return psuHandles.Length > 0;
            }

            public bool TryGetPsuProperties(IntPtr handle, out IntelSystemManagementPowerSupplyProperties properties)
            {
                properties = new IntelSystemManagementPowerSupplyProperties { HaveFan = 1 };

                return !InvalidTelemetry;
            }

            public bool TryGetPsuState(IntPtr handle, out IntelSystemManagementPowerSupplyState state)
            {
                state = new IntelSystemManagementPowerSupplyState
                {
                    Temperature   = 42,
                    Current       = 2500,
                    FanFailed     = 1,
                    VoltageStatus = IntelSystemManagementPowerSupplyVoltageStatus.Over,
                };

                return !InvalidTelemetry;
            }

            public bool TryGetTemperatureHandles(IntPtr device, out IntelSystemManagementTemperatureHandleInfo[] temperatureHandles)
            {
                temperatureHandles = new[]
                {
                    new IntelSystemManagementTemperatureHandleInfo(new IntPtr(80), IntelSystemManagementTemperatureSensorType.Gpu),
                    new IntelSystemManagementTemperatureHandleInfo(new IntPtr(81), IntelSystemManagementTemperatureSensorType.Memory),
                    new IntelSystemManagementTemperatureHandleInfo(new IntPtr(82), IntelSystemManagementTemperatureSensorType.GpuBoard),
                    new IntelSystemManagementTemperatureHandleInfo(new IntPtr(83), IntelSystemManagementTemperatureSensorType.VoltageRegulator),
                    new IntelSystemManagementTemperatureHandleInfo(new IntPtr(84), IntelSystemManagementTemperatureSensorType.Global),
                    new IntelSystemManagementTemperatureHandleInfo(new IntPtr(85), IntelSystemManagementTemperatureSensorType.Unknown),
                };

                return temperatureHandles.Length > 0;
            }

            public bool TryGetTemperatureState(IntPtr handle, out double temperature)
            {
                temperature = handle.ToInt64() switch
                {
                    80 => 63,
                    81 => 72,
                    82 => 55,
                    83 => 68,
                    _  => 61,
                };

                return !InvalidTelemetry;
            }

            #endregion

            #region Private

            private static int Next(Dictionary<IntPtr, int> reads, IntPtr handle)
            {
                reads.TryGetValue(handle, out int count);
                reads[handle] = count + 1;

                return count;
            }

            #endregion
        }

        #endregion
    }
}
