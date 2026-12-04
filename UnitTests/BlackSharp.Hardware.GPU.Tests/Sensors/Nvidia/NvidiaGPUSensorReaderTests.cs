// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Nvidia;
using BlackSharp.Hardware.GPU.Interop.Nvidia.Delegates;
using BlackSharp.Hardware.GPU.Interop.Nvidia.Enums;
using BlackSharp.Hardware.GPU.Interop.Nvidia.Structures;
using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Sensors.Nvidia;
using System.Buffers.Binary;
using System.Reflection;
using System.Text;

namespace BlackSharp.Hardware.GPU.Tests.Sensors.Nvidia
{
    /// <summary>
    /// Verifies NVIDIA telemetry and fan control through scripted NVAPI delegates.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public sealed class NvidiaGPUSensorReaderTests
    {
        #region Public

        /// <summary>
        /// Verifies that an electrical domain's configured maximum leaves the GPU power limit available to NVML.
        /// </summary>
        [TestMethod]
        public void ReaderKeepsDomainLimitsSeparateFromBoardPowerLimit()
        {
            // Arrange
            using var native = new NvidiaNativeScope();
            ConfigureCommonNativeState(native);

            native.Set("_getPowerPolicyInfo", new NvidiaGpuDelegates.NvidiaGpuGetPowerPolicyInfoDelegate(
                (NvidiaPhysicalGpuHandle handle, byte[] info) =>
                {
                    Array.Clear(info, 4, 32);
                    info[4] = (1 << 2) | (1 << 7);

                    BinaryPrimitives.WriteUInt32LittleEndian(info.AsSpan(22296), 1     );
                    BinaryPrimitives.WriteUInt32LittleEndian(info.AsSpan(22316), 200000);
                    BinaryPrimitives.WriteUInt32LittleEndian(info.AsSpan(75316), 2     );
                    BinaryPrimitives.WriteUInt32LittleEndian(info.AsSpan(75336), 19000 );

                    return NvidiaStatus.Ok;
                }));

            native.Set("_getPowerPolicyMeasurements", new NvidiaGpuDelegates.NvidiaGpuGetPowerPolicyMeasurementsDelegate(
                (NvidiaPhysicalGpuHandle handle, byte[] measurements) =>
                {
                    BinaryPrimitives.WriteUInt32LittleEndian(measurements.AsSpan(32904 ), 1    );
                    BinaryPrimitives.WriteUInt32LittleEndian(measurements.AsSpan(32912 ), 13432);
                    BinaryPrimitives.WriteUInt32LittleEndian(measurements.AsSpan(103824), 2    );
                    BinaryPrimitives.WriteUInt32LittleEndian(measurements.AsSpan(103832), 1261 );

                    return NvidiaStatus.Ok;
                }));

            var reader = new NvidiaGPUSensorReader(CreateIdentity(), null);

            // Act
            var snapshot = reader.Read(0);
            snapshot.FillMissingFrom(new GPULiveSensorSnapshot { PowerLimit = 200.0 });

            // Assert
            Assert.AreEqual(200.0, snapshot.PowerLimit);

            Assert.HasCount(1, snapshot.PowerPolicySensors);

            Assert.AreEqual(NvidiaGpuPowerPolicyDomain.BoardPower1, snapshot.PowerPolicySensors[0].Domain);
            Assert.AreEqual(1.261, snapshot.PowerPolicySensors[0].Value);
        }

        /// <summary>
        /// Verifies complete modern NVAPI telemetry and fan-control paths.
        /// </summary>
        [TestMethod]
        public void ReaderProcessesCompleteModernSnapshotAndFanControl()
        {
            // Arrange
            using var native = new NvidiaNativeScope();

            ConfigureCommonNativeState(native);

            // Act and assert
            var reader   = new NvidiaGPUSensorReader(CreateIdentity(), null);
            var snapshot = reader.Read(0);

            Assert.IsTrue(snapshot.HasAnyValue);

            Assert.AreEqual("NVIDIA GeForce RTX 4090", snapshot.DeviceName);

            Assert.IsTrue(snapshot.CoreTemperature.HasValue);
            Assert.IsTrue(snapshot.MemoryTemperature.HasValue);

            Assert.AreEqual(74.0, snapshot.MemoryJunctionTemperature);

            Assert.IsTrue(snapshot.MeasuredCoreClock.HasValue);
            Assert.IsTrue(snapshot.CoreLoad.HasValue);
            Assert.IsTrue(snapshot.BoardPower.HasValue);
            Assert.IsTrue(snapshot.DedicatedMemoryUsedMB.HasValue);
            Assert.IsTrue(snapshot.CoreVoltage.HasValue);

            Assert.IsNotEmpty(snapshot.Fans);

            var controls = reader.GetFanControls("gpu/nvidia", index => "fan/" + index, true);

            Assert.HasCount(2, controls);

            Assert.IsTrue(reader.TrySetManualFanDutyPercent(controls[0], 125));
            Assert.IsTrue(reader.TrySetAutomaticFanControl(controls[0]));

            var readOnlyControls = reader.GetFanControls("gpu/nvidia", index => "fan/" + index, false);

            Assert.HasCount(2, readOnlyControls);

            Assert.IsFalse(reader.TrySetManualFanDutyPercent(readOnlyControls[0], 50));
            Assert.IsFalse(reader.TrySetAutomaticFanControl(readOnlyControls[0]));
            Assert.IsFalse(reader.TrySetManualFanDutyPercent(null, 50));
            Assert.IsFalse(reader.TrySetAutomaticFanControl(null));
        }

        /// <summary>
        /// Verifies that RTX 50-series memory junction telemetry uses the dedicated NVAPI sensor slot.
        /// </summary>
        [TestMethod]
        public void ReaderUsesRtx50MemoryJunctionSensor()
        {
            // Arrange
            using var native = new NvidiaNativeScope();

            ConfigureCommonNativeState(native);

            native.Set("_getFullName", new NvidiaGpuDelegates.NvidiaGpuGetFullNameDelegate(
                (NvidiaPhysicalGpuHandle handle, StringBuilder name) =>
                {
                    name.Append("NVIDIA GeForce RTX 5090");

                    return NvidiaStatus.Ok;
                }));

            // Act
            var snapshot = new NvidiaGPUSensorReader(CreateIdentity(), null).Read(0);

            // Assert
            Assert.AreEqual(72.0, snapshot.MemoryJunctionTemperature);
            Assert.AreEqual(68.0, snapshot.MemoryTemperature);
        }

        /// <summary>
        /// Verifies legacy usage, tachometer, cooler, and unavailable-handle fallbacks.
        /// </summary>
        [TestMethod]
        public void ReaderUsesLegacyFallbacksAndHandlesUnavailableSession()
        {
            // Arrange
            using var native = new NvidiaNativeScope();

            ConfigureCommonNativeState(native);
            native.Set("_getDynamicPstatesInfoEx", new NvidiaGpuDelegates.NvidiaGpuGetDynamicPstatesInfoExDelegate(
                (NvidiaPhysicalGpuHandle handle, ref NvidiaDynamicPStatesInfo value) => NvidiaStatus.FunctionNotFound));
            native.Set("_getFanCoolersStatus", new NvidiaGpuDelegates.NvidiaGpuGetFanCoolersStatusDelegate(
                (NvidiaPhysicalGpuHandle handle, ref NvidiaFanCoolersStatus value) => NvidiaStatus.FunctionNotFound));
            native.Set("_getFanCoolersControl", null);

            // Act and assert
            var reader   = new NvidiaGPUSensorReader(CreateIdentity(), null);
            var snapshot = reader.Read(0);
            var controls = reader.GetFanControls("gpu/nvidia", index => "fan/" + index, true);

            Assert.IsTrue(snapshot.HasAnyValue);
            Assert.IsTrue(snapshot.CoreLoad.HasValue);

            Assert.IsNotEmpty(snapshot.Fans);

            Assert.HasCount(2, controls);

            native.Set("_available", false);
            native.Set("_generation", 2);

            Assert.IsFalse(reader.Read(0).HasAnyValue);

            Assert.IsEmpty(reader.GetFanControls("gpu/nvidia", _ => string.Empty, true));
        }

        /// <summary>
        /// Verifies constructor validation and process-wide status handling.
        /// </summary>
        [TestMethod]
        public void ReaderAndNativeStatusValidateFailurePaths()
        {
            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new NvidiaGPUSensorReader(null, null));

            using var native = new NvidiaNativeScope();

            native.Set("_initialized", true);
            native.Set("_available", false);
            native.Set("_resetRequired", false);

            Assert.IsFalse(NvidiaGpuNativeMethods.IsOk(NvidiaStatus.InvalidHandle));

            Assert.IsTrue(NvidiaGpuNativeMethods.ResetFailedSession());

            Assert.IsFalse(NvidiaGpuNativeMethods.ResetFailedSession());
        }

        #endregion

        #region Private

        private static void ConfigureCommonNativeState(NvidiaNativeScope native)
        {
            native.Set("_initialized", true);
            native.Set("_available", true);
            native.Set("_nativeInitialized", false);
            native.Set("_resetRequired", false);
            native.Set("_generation", 1);

            native.Set("_enumPhysicalGpus", new NvidiaGpuDelegates.NvidiaGpuEnumPhysicalGpusDelegate(
                (NvidiaPhysicalGpuHandle[] handles, out int count) =>
                {
                    handles[0] = default;
                    count      = 1;

                    return NvidiaStatus.Ok;
                }));
            native.Set("_getBusID", new NvidiaGpuDelegates.NvidiaGpuGetBusIDDelegate(
                (NvidiaPhysicalGpuHandle handle, out uint busID) =>
                {
                    busID = 1;

                    return NvidiaStatus.Ok;
                }));
            native.Set("_getPciIdentifiers", new NvidiaGpuDelegates.NvidiaGpuGetPciIdentifiersDelegate(
                (NvidiaPhysicalGpuHandle handle, out uint deviceID, out uint subsystemID, out uint revisionID, out uint externalDeviceID) =>
                {
                    deviceID         = 0x2684;
                    subsystemID      = 0x145810DE;
                    revisionID       = 1;
                    externalDeviceID = 0x2684;

                    return NvidiaStatus.Ok;
                }));
            native.Set("_getFullName", new NvidiaGpuDelegates.NvidiaGpuGetFullNameDelegate(
                (NvidiaPhysicalGpuHandle handle, StringBuilder name) =>
                {
                    name.Append("NVIDIA GeForce RTX 4090");

                    return NvidiaStatus.Ok;
                }));
            native.Set("_getAllClockFrequencies", new NvidiaGpuDelegates.NvidiaGpuGetAllClockFrequenciesDelegate(
                (NvidiaPhysicalGpuHandle handle, ref NvidiaGpuClockFrequencies clocks) =>
                {
                    clocks.Clocks[(int)NvidiaGpuPublicClockID.Graphics]  = CreateClock(2100000);
                    clocks.Clocks[(int)NvidiaGpuPublicClockID.Memory]    = CreateClock(10500000);
                    clocks.Clocks[(int)NvidiaGpuPublicClockID.Processor] = CreateClock(2100000);
                    clocks.Clocks[(int)NvidiaGpuPublicClockID.Video]     = CreateClock(1800000);

                    return NvidiaStatus.Ok;
                }));
            native.Set("_measureClockCounter", new NvidiaGpuDelegates.NvidiaGpuMeasureClockCounterDelegate(
                (NvidiaPhysicalGpuHandle handle, ref NvidiaClockCounterMeasurement measurement) =>
                {
                    measurement.Frequency = 2000000 + measurement.Domain * 100000;

                    return NvidiaStatus.Ok;
                }));
            native.Set("_getThermalSensors", new NvidiaGpuDelegates.NvidiaGpuGetThermalSensorsDelegate(
                (NvidiaPhysicalGpuHandle handle, ref NvidiaThermalSensors sensors) =>
                {
                    if (sensors.Mask >= (1u << 10))
                    {
                        return NvidiaStatus.FunctionNotFound;
                    }

                    sensors.Temperatures[1] = 70 * 256;
                    sensors.Temperatures[2] = 72 * 256;
                    sensors.Temperatures[7] = 74 * 256;
                    sensors.Temperatures[9] = 76 * 256;

                    return NvidiaStatus.Ok;
                }));
            native.Set("_getThermalSettings", new NvidiaGpuDelegates.NvidiaGpuGetThermalSettingsDelegate(
                (NvidiaPhysicalGpuHandle handle, int index, ref NvidiaThermalSettings settings) =>
                {
                    settings.Count                 = 2;
                    settings.Sensor[0].Target      = NvidiaThermalTarget.Gpu;
                    settings.Sensor[0].CurrentTemp = 65;
                    settings.Sensor[1].Target      = NvidiaThermalTarget.Memory;
                    settings.Sensor[1].CurrentTemp = 68;

                    return NvidiaStatus.Ok;
                }));
            native.Set("_getFanCoolersStatus", new NvidiaGpuDelegates.NvidiaGpuGetFanCoolersStatusDelegate(
                (NvidiaPhysicalGpuHandle handle, ref NvidiaFanCoolersStatus status) =>
                {
                    status.Count                    = 2;
                    status.Items[0].CoolerID        = 10;
                    status.Items[0].CurrentRpm      = 1200;
                    status.Items[0].CurrentMinLevel = 20;
                    status.Items[0].CurrentMaxLevel = 100;
                    status.Items[0].CurrentLevel    = 45;
                    status.Items[1].CoolerID        = 11;
                    status.Items[1].CurrentRpm      = 1100;
                    status.Items[1].CurrentMinLevel = 20;
                    status.Items[1].CurrentMaxLevel = 100;
                    status.Items[1].CurrentLevel    = 40;

                    return NvidiaStatus.Ok;
                }));
            native.Set("_getFanCoolersControl", new NvidiaGpuDelegates.NvidiaGpuGetFanCoolersControlDelegate(
                (NvidiaPhysicalGpuHandle handle, ref NvidiaFanCoolerControl control) =>
                {
                    control.Count                = 2;
                    control.Items[0].CoolerID    = 10;
                    control.Items[0].Level       = 45;
                    control.Items[0].ControlMode = NvidiaFanControlMode.Manual;
                    control.Items[1].CoolerID    = 11;
                    control.Items[1].Level       = 40;
                    control.Items[1].ControlMode = NvidiaFanControlMode.Auto;

                    return NvidiaStatus.Ok;
                }));
            native.Set("_setFanCoolersControl", new NvidiaGpuDelegates.NvidiaGpuSetFanCoolersControlDelegate(
                (NvidiaPhysicalGpuHandle handle, ref NvidiaFanCoolerControl control) => NvidiaStatus.Ok));
            native.Set("_getCoolerSettings", new NvidiaGpuDelegates.NvidiaGpuGetCoolerSettingsDelegate(
                (NvidiaPhysicalGpuHandle handle, NvidiaCoolerTarget target, ref NvidiaCoolerSettings settings) =>
                {
                    settings.Count                   = 2;
                    settings.Cooler[0].CurrentMin    = 20;
                    settings.Cooler[0].CurrentMax    = 100;
                    settings.Cooler[0].CurrentLevel  = 45;
                    settings.Cooler[0].CurrentPolicy = (int)NvidiaCoolerPolicy.Manual;
                    settings.Cooler[1].CurrentMin    = 20;
                    settings.Cooler[1].CurrentMax    = 100;
                    settings.Cooler[1].CurrentLevel  = 40;

                    return NvidiaStatus.Ok;
                }));
            native.Set("_setCoolerLevels", new NvidiaGpuDelegates.NvidiaGpuSetCoolerLevelsDelegate(
                (NvidiaPhysicalGpuHandle handle, uint index, ref NvidiaCoolerLevels levels) => NvidiaStatus.Ok));
            native.Set("_getTachReading", new NvidiaGpuDelegates.NvidiaGpuGetTachReadingDelegate(
                (NvidiaPhysicalGpuHandle handle, out int rpm) =>
                {
                    rpm = 1250;

                    return NvidiaStatus.Ok;
                }));
            native.Set("_getDynamicPstatesInfoEx", new NvidiaGpuDelegates.NvidiaGpuGetDynamicPstatesInfoExDelegate(
                (NvidiaPhysicalGpuHandle handle, ref NvidiaDynamicPStatesInfo states) =>
                {
                    states.Utilizations[0].IsPresent  = true;
                    states.Utilizations[0].Percentage = 75;
                    states.Utilizations[1].IsPresent  = true;
                    states.Utilizations[1].Percentage = 55;
                    states.Utilizations[2].IsPresent  = true;
                    states.Utilizations[2].Percentage = 35;

                    return NvidiaStatus.Ok;
                }));
            native.Set("_getUsages", new NvidiaGpuDelegates.NvidiaGpuGetUsagesDelegate(
                (NvidiaPhysicalGpuHandle handle, ref NvidiaUsages usages) =>
                {
                    usages.Entries[0].IsPresent  = 1;
                    usages.Entries[0].Percentage = 65;
                    usages.Entries[1].IsPresent  = 1;
                    usages.Entries[1].Percentage = 45;
                    usages.Entries[2].IsPresent  = 1;
                    usages.Entries[2].Percentage = 25;

                    return NvidiaStatus.Ok;
                }));
            native.Set("_getPowerTopology", new NvidiaGpuDelegates.NvidiaGpuGetPowerTopologyDelegate(
                (NvidiaPhysicalGpuHandle handle, ref NvidiaPowerTopology topology) =>
                {
                    topology.Count                 = 2;
                    topology.Entries[0].Domain     = NvidiaPowerTopologyDomain.Board;
                    topology.Entries[0].PowerUsage = 320000;
                    topology.Entries[1].Domain     = NvidiaPowerTopologyDomain.Gpu;
                    topology.Entries[1].PowerUsage = 280000;

                    return NvidiaStatus.Ok;
                }));
            native.Set("_getMemoryInfoEx", new NvidiaGpuDelegates.NvidiaGpuGetMemoryInfoExDelegate(
                (NvidiaPhysicalGpuHandle handle, ref NvidiaMemoryInfoEx memory) =>
                {
                    memory.DedicatedVideoMemory                 = 24UL * 1024 * 1024 * 1024;
                    memory.CurrentAvailableDedicatedVideoMemory = 16UL * 1024 * 1024 * 1024;

                    return NvidiaStatus.Ok;
                }));
            native.Set("_getVoltRailsStatus", new NvidiaGpuDelegates.NvidiaGpuGetVoltRailsStatusDelegate(
                (NvidiaPhysicalGpuHandle handle, ref NvidiaVoltRailsStatus status) =>
                {
                    status.CoreMicrovolts = 1050000;

                    return NvidiaStatus.Ok;
                }));
        }

        private static NvidiaGpuClockFrequenciesDomain CreateClock(uint frequency)
        {
            return new NvidiaGpuClockFrequenciesDomain(frequency, true);
        }

        private static GPUDeviceIdentity CreateIdentity()
        {
            return new GPUDeviceIdentity(
                0,
                0x10DE,
                0x2684,
                0x10DE,
                0x1458,
                1,
                new GPUPciAddress(0, 1, 0, 0),
                "PCI\\VEN_10DE&DEV_2684",
                "NVIDIA GPU",
                "NVIDIA GPU",
                "NVIDIA",
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                new GPURegistryData());
        }

        #endregion

        #region Nested Types

        sealed class NvidiaNativeScope : IDisposable
        {
            #region Fields

            readonly Dictionary<FieldInfo, object> _originalValues = new();

            #endregion

            #region Public

            public void Dispose()
            {
                foreach (var item in _originalValues)
                {
                    item.Key.SetValue(null, item.Value);
                }
            }

            public void Set(string name, object value)
            {
                var field = typeof(NvidiaGpuNativeMethods).GetField(name, BindingFlags.NonPublic | BindingFlags.Static);

                Assert.IsNotNull(field);

                if (!_originalValues.ContainsKey(field))
                {
                    _originalValues.Add(field, field.GetValue(null));
                }

                field.SetValue(null, value);
            }

            #endregion
        }

        #endregion
    }
}
