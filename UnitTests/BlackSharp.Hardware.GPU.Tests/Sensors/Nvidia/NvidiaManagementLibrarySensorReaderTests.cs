// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Nvidia;
using BlackSharp.Hardware.GPU.Interop.Nvidia.Delegates;
using BlackSharp.Hardware.GPU.Interop.Nvidia.Enums;
using BlackSharp.Hardware.GPU.Interop.Nvidia.Structures;
using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Sensors.Nvidia;
using System.Reflection;
using System.Text;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.GPU.Tests.Sensors.Nvidia
{
    /// <summary>
    /// Verifies NVML telemetry and fan control through scripted delegates.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public sealed class NvidiaManagementLibrarySensorReaderTests
    {
        #region Public

        /// <summary>
        /// Verifies enforced power limit precedence and the fallback to the configured limit.
        /// </summary>
        /// <param name="enforcedLimit">The scripted enforced limit in milliwatts.</param>
        /// <param name="expectedWatts">The expected limit in watts.</param>
        [DataRow(200000u, 200d)]
        [DataRow(0u, 220d)]
        [DataRow(uint.MaxValue, 220d)]
        [TestMethod]
        public void ReaderPrefersAvailableEnforcedPowerLimit(uint enforcedLimit, double expectedWatts)
        {
            // Arrange
            using var native = new NvidiaManagementLibraryNativeScope();
            ConfigureSuccessfulSession(native);

            native.Set("_getEnforcedPowerLimit", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetPowerLimitDelegate(
                (NvidiaManagementLibraryDeviceHandle device, out uint value) =>
                {
                    value = enforcedLimit;
                    return NvidiaManagementLibraryResult.Success;
                }));

            native.Set("_getPowerLimit", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetPowerLimitDelegate(
                (NvidiaManagementLibraryDeviceHandle device, out uint value) =>
                {
                    value = 220000;
                    return NvidiaManagementLibraryResult.Success;
                }));

            var reader = new NvidiaManagementLibrarySensorReader(CreateIdentity());

            // Act
            var snapshot = reader.Read(0);

            // Assert
            Assert.AreEqual(expectedWatts, snapshot.PowerLimit);
        }

        /// <summary>
        /// Verifies the readings of the active, default and maximum configurable limits.
        /// </summary>
        [TestMethod]
        public void ReaderKeepsDistinctPowerLimits()
        {
            // Arrange
            using var native = new NvidiaManagementLibraryNativeScope();
            ConfigureSuccessfulSession(native);

            native.Set("_getEnforcedPowerLimit", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetPowerLimitDelegate(
                (NvidiaManagementLibraryDeviceHandle device, out uint value) =>
                {
                    value = 55000;
                    return NvidiaManagementLibraryResult.Success;
                }));

            native.Set("_getDefaultPowerLimit", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetPowerLimitDelegate(
                (NvidiaManagementLibraryDeviceHandle device, out uint value) =>
                {
                    value = 200000;
                    return NvidiaManagementLibraryResult.Success;
                }));

            native.Set("_getPowerLimitRange", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetPowerLimitConstraintsDelegate(
                (NvidiaManagementLibraryDeviceHandle device, out uint minimum, out uint maximum) =>
                {
                    minimum = 50000;
                    maximum = 220000;
                    return NvidiaManagementLibraryResult.Success;
                }));

            var reader = new NvidiaManagementLibrarySensorReader(CreateIdentity());

            // Act
            var snapshot = reader.Read(0);

            // Assert
            Assert.AreEqual(55.0 , snapshot.PowerLimit);
            Assert.AreEqual(200.0, snapshot.DefaultPowerLimit);
            Assert.AreEqual(220.0, snapshot.MaximumPowerLimit);
        }

        /// <summary>
        /// Verifies that the default power limit is retried after the retry interval and cached on success.
        /// </summary>
        [TestMethod]
        public void ReaderRetriesUnavailableDefaultPowerLimit()
        {
            // Arrange
            using var native = new NvidiaManagementLibraryNativeScope();
            ConfigureSuccessfulSession(native);

            int queryCount = 0;

            native.Set("_getDefaultPowerLimit", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetPowerLimitDelegate(
                (NvidiaManagementLibraryDeviceHandle device, out uint value) =>
                {
                    ++queryCount;
                    value = queryCount == 1 ? 0u : 200000u;
                    return NvidiaManagementLibraryResult.Success;
                }));

            var reader = new NvidiaManagementLibrarySensorReader(CreateIdentity());

            var retryTimestamp = typeof(NvidiaManagementLibrarySensorReader)
                .GetField("_powerLimitRetryTimestamp", BindingFlags.NonPublic | BindingFlags.Instance);

            Assert.IsNotNull(retryTimestamp);

            // Act
            var unavailable = reader.Read(0).DefaultPowerLimit;
            var pending     = reader.Read(0).DefaultPowerLimit;
            retryTimestamp.SetValue(reader, 0L);

            var recovered   = reader.Read(0).DefaultPowerLimit;
            retryTimestamp.SetValue(reader, 0L);

            var cached      = reader.Read(0).DefaultPowerLimit;

            // Assert
            Assert.IsNull(unavailable);
            Assert.IsNull(pending);

            Assert.AreEqual(200.0, recovered);
            Assert.AreEqual(200.0, cached);
            Assert.AreEqual(2, queryCount);
        }

        /// <summary>
        /// Verifies a complete NVML snapshot and writable fan controls.
        /// </summary>
        [TestMethod]
        public void ReaderProcessesCompleteSnapshotAndFanControls()
        {
            // Arrange
            using var native = new NvidiaManagementLibraryNativeScope();

            ConfigureSuccessfulSession(native);

            // Act and assert
            var reader   = new NvidiaManagementLibrarySensorReader(CreateIdentity());
            var snapshot = reader.Read(0);

            Assert.AreEqual("Scripted NVIDIA GPU", snapshot.DeviceName               );
            Assert.AreEqual(67.0                 , snapshot.CoreTemperature          );
            Assert.AreEqual(79.0                 , snapshot.MemoryJunctionTemperature);
            Assert.AreEqual(2100.0               , snapshot.CoreClock                );
            Assert.AreEqual(10500.0              , snapshot.MemoryClock              );
            Assert.AreEqual(1800.0               , snapshot.ShaderClock              );
            Assert.AreEqual(1600.0               , snapshot.VideoClock               );
            Assert.AreEqual(64.0                 , snapshot.CoreLoad                 );
            Assert.AreEqual(25.0                 , snapshot.MemoryLoad               );
            Assert.AreEqual(38.0                 , snapshot.VideoEncodeLoad          );
            Assert.AreEqual(0.0                  , snapshot.VideoDecodeLoad          );
            Assert.AreEqual(285.0                , snapshot.PackagePower             );

            Assert.IsTrue(snapshot.DedicatedMemoryUsedMB > 0);
            Assert.IsTrue(snapshot.PciRxThroughputMBPerSecond > 0);
            Assert.IsTrue(snapshot.PciTxThroughputMBPerSecond > 0);

            Assert.HasCount(2, snapshot.Fans);

            Assert.AreEqual(1200.0, snapshot.Fans[0].Rpm);
            Assert.AreEqual(1300.0, snapshot.Fans[1].Rpm);

            var controls = reader.GetFanControls("gpu/nvml", index => "fan/" + index, true);

            Assert.HasCount(2, controls);

            Assert.IsTrue(reader.TrySetManualFanDutyPercent(controls[0], 150));
            Assert.IsTrue(reader.TrySetAutomaticFanControl(controls[0]));

            var readOnly = reader.GetFanControls("gpu/nvml", index => "fan/" + index, false);

            Assert.IsFalse(reader.TrySetManualFanDutyPercent(readOnly[0], 50));
            Assert.IsFalse(reader.TrySetAutomaticFanControl(readOnly[0]));
            Assert.IsFalse(reader.TrySetManualFanDutyPercent(null, 50));
            Assert.IsFalse(reader.TrySetAutomaticFanControl(null));
        }

        /// <summary>
        /// Verifies that each video engine can supply its own valid load when the other engine and GPU load are unavailable.
        /// </summary>
        /// <param name="decoderAvailable">Indicates whether the decoder query succeeds with a valid percentage.</param>
        [DataRow(true)]
        [DataRow(false)]
        [TestMethod]
        public void ReaderKeepsVideoEngineLoadsIndependent(bool decoderAvailable)
        {
            // Arrange
            using var native = new NvidiaManagementLibraryNativeScope();
            ConfigureSuccessfulSession(native);

            native.Set("_getUtilization", null);

            native.Set("_getEncoderUtilization", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetVideoUtilizationDelegate(
                (NvidiaManagementLibraryDeviceHandle device, out uint percent, out uint samplingPeriodMicroseconds) =>
                {
                    percent                    = decoderAvailable ? 101u : 38u;
                    samplingPeriodMicroseconds = 200_000;

                    return NvidiaManagementLibraryResult.Success;
                }));

            native.Set("_getDecoderUtilization", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetVideoUtilizationDelegate(
                (NvidiaManagementLibraryDeviceHandle device, out uint percent, out uint samplingPeriodMicroseconds) =>
                {
                    percent                    = 24;
                    samplingPeriodMicroseconds = 200_000;

                    return decoderAvailable ? NvidiaManagementLibraryResult.Success : (NvidiaManagementLibraryResult)3;
                }));

            // Act
            var snapshot = new NvidiaManagementLibrarySensorReader(CreateIdentity()).Read(0);

            // Assert
            Assert.IsNull(snapshot.CoreLoad);

            Assert.AreEqual(decoderAvailable ? (double?)null : 38, snapshot.VideoEncodeLoad);
            Assert.AreEqual(decoderAvailable ? 24 : (double?)null, snapshot.VideoDecodeLoad);
        }

        /// <summary>
        /// Ensures an unsupported NVML memory field cannot be shown as a junction temperature.
        /// </summary>
        [TestMethod]
        public void ReaderOmitsUnsupportedMemoryJunctionField()
        {
            // Arrange
            using var native = new NvidiaManagementLibraryNativeScope();

            ConfigureSuccessfulSession(native);

            native.Set("_getFieldValues", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetFieldValuesDelegate(
                (NvidiaManagementLibraryDeviceHandle device, int count, ref NvidiaManagementLibraryFieldValue field) =>
                {
                    field.Result    = (NvidiaManagementLibraryResult)3;
                    field.ValueType = 1;
                    field.Value     = 79;

                    return NvidiaManagementLibraryResult.Success;
                }));

            // Act
            var snapshot = new NvidiaManagementLibrarySensorReader(CreateIdentity()).Read(0);

            // Assert
            Assert.IsNull(snapshot.MemoryJunctionTemperature);
            Assert.AreEqual(67.0, snapshot.CoreTemperature);
        }

        /// <summary>
        /// Verifies platform-appropriate device lookup, the unindexed single-fan API and failed-session reset.
        /// </summary>
        [TestMethod]
        public void ReaderUsesSingleFanApiAndHandlesFailedSession()
        {
            // Arrange
            using var native = new NvidiaManagementLibraryNativeScope();

            ConfigureSuccessfulSession(native);

            var useIndexFallback = PlatformOperatingSystem.IsWindows();
            int indexLookupCount = 0;

            native.Set("_getDeviceByPciBusID", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetDeviceByPciBusIDDelegate(
                (string pciBusID, out NvidiaManagementLibraryDeviceHandle device) =>
                {
                    device = default;

                    return useIndexFallback
                        ? (NvidiaManagementLibraryResult)2
                        : NvidiaManagementLibraryResult.Success;
                }));

            native.Set("_getDeviceByIndex", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetDeviceByIndexDelegate(
                (int index, out NvidiaManagementLibraryDeviceHandle device) =>
                {
                    ++indexLookupCount;
                    device = default;

                    return NvidiaManagementLibraryResult.Success;
                }));

            native.Set("_getNumFans", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetNumFansDelegate(
                (NvidiaManagementLibraryDeviceHandle device, out uint count) =>
                {
                    count = 0;

                    return (NvidiaManagementLibraryResult)2;
                }));

            native.Set("_getFanSpeedV2", null);
            native.Set("_getFanControlPolicy", null);
            native.Set("_setFanSpeed", null);
            native.Set("_setDefaultFanSpeed", null);

            // Act and assert
            var reader   = new NvidiaManagementLibrarySensorReader(CreateIdentity());
            var snapshot = reader.Read(0);
            var controls = reader.GetFanControls("gpu/nvml", index => "fan/" + index, true);

            Assert.IsTrue(snapshot.HasAnyValue);

            Assert.HasCount(1, snapshot.Fans);
            Assert.AreEqual(1200.0, snapshot.Fans[0].Rpm);

            Assert.HasCount(1, controls);
            Assert.AreEqual(useIndexFallback ? 1 : 0, indexLookupCount);

            Assert.IsTrue(controls[0].IsWriteRestricted);
            Assert.IsFalse(reader.TrySetManualFanDutyPercent(controls[0], 50));
            Assert.IsFalse(reader.TrySetAutomaticFanControl(controls[0]));

            native.Set("_available", false);
            native.Set("_generation", 45);

            Assert.IsFalse(reader.Read(0).HasAnyValue);

            Assert.IsEmpty(reader.GetFanControls("gpu/nvml", _ => string.Empty, true));
        }

        /// <summary>
        /// Verifies constructor validation and native status reset behavior.
        /// </summary>
        [TestMethod]
        public void ReaderAndNativeSessionValidateFailurePaths()
        {
            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new NvidiaManagementLibrarySensorReader(null));

            using var native = new NvidiaManagementLibraryNativeScope();

            native.Set("_initialized", true);
            native.Set("_available", true);
            native.Set("_resetRequired", false);
            native.Set("_generation", 80);
            native.Set("_getDeviceByPciBusID", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetDeviceByPciBusIDDelegate(
                (string pciBusID, out NvidiaManagementLibraryDeviceHandle device) =>
                {
                    device = default;

                    return NvidiaManagementLibraryResult.GpuIsLost;
                }));
            native.Set("_getDeviceByIndex", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetDeviceByIndexDelegate(
                (int index, out NvidiaManagementLibraryDeviceHandle device) =>
                {
                    device = default;

                    return NvidiaManagementLibraryResult.DriverNotLoaded;
                }));

            var reader = new NvidiaManagementLibrarySensorReader(CreateIdentity());

            Assert.IsFalse(reader.Read(0).HasAnyValue);

            Assert.IsTrue(NvidiaManagementLibraryNativeMethods.ResetFailedSession());

            Assert.IsFalse(NvidiaManagementLibraryNativeMethods.ResetFailedSession());
        }

        #endregion

        #region Private

        private static void ConfigureSuccessfulSession(NvidiaManagementLibraryNativeScope native)
        {
            native.Set("_initialized", true);
            native.Set("_available", true);
            native.Set("_nativeInitialized", false);
            native.Set("_resetRequired", false);
            native.Set("_generation", 44);

            native.Set("_getDeviceByPciBusID", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetDeviceByPciBusIDDelegate(
                (string pciBusID, out NvidiaManagementLibraryDeviceHandle device) =>
                {
                    device = default;

                    return NvidiaManagementLibraryResult.Success;
                }));

            native.Set("_getDeviceByIndex", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetDeviceByIndexDelegate(
                (int index, out NvidiaManagementLibraryDeviceHandle device) =>
                {
                    device = default;

                    return NvidiaManagementLibraryResult.Success;
                }));

            native.Set("_getDeviceName", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetDeviceNameDelegate(
                (NvidiaManagementLibraryDeviceHandle device, StringBuilder name, uint length) =>
                {
                    name.Append("Scripted NVIDIA GPU");

                    return NvidiaManagementLibraryResult.Success;
                }));

            native.Set("_getTemperature", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetTemperatureDelegate(
                (NvidiaManagementLibraryDeviceHandle device, NvidiaManagementLibraryTemperatureSensor sensor, out uint temperature) =>
                {
                    temperature = 67;

                    return NvidiaManagementLibraryResult.Success;
                }));

            native.Set("_getFieldValues", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetFieldValuesDelegate(
                (NvidiaManagementLibraryDeviceHandle device, int count, ref NvidiaManagementLibraryFieldValue field) =>
                {
                    Assert.AreEqual(1, count);
                    Assert.AreEqual(82u, field.FieldID);

                    field.Result    = NvidiaManagementLibraryResult.Success;
                    field.ValueType = 1;
                    field.Value     = 79;

                    return NvidiaManagementLibraryResult.Success;
                }));

            native.Set("_getClockInfo", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetClockInfoDelegate(
                (NvidiaManagementLibraryDeviceHandle device, NvidiaManagementLibraryClockType type, out uint megahertz) =>
                {
                    megahertz = type switch
                    {
                        NvidiaManagementLibraryClockType.Graphics => 2100,
                        NvidiaManagementLibraryClockType.Memory   => 10500,
                        NvidiaManagementLibraryClockType.Shader   => 1800,
                        _                                         => 1600,
                    };

                    return NvidiaManagementLibraryResult.Success;
                }));

            native.Set("_getUtilization", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetUtilizationDelegate(
                (NvidiaManagementLibraryDeviceHandle device, out NvidiaManagementLibraryUtilization utilization) =>
                {
                    utilization = new NvidiaManagementLibraryUtilization { Gpu = 64, Memory = 35 };

                    return NvidiaManagementLibraryResult.Success;
                }));

            native.Set("_getEncoderUtilization", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetVideoUtilizationDelegate(
                (NvidiaManagementLibraryDeviceHandle device, out uint percent, out uint samplingPeriodMicroseconds) =>
                {
                    percent                    = 38;
                    samplingPeriodMicroseconds = 200_000;

                    return NvidiaManagementLibraryResult.Success;
                }));

            native.Set("_getDecoderUtilization", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetVideoUtilizationDelegate(
                (NvidiaManagementLibraryDeviceHandle device, out uint percent, out uint samplingPeriodMicroseconds) =>
                {
                    percent                    = 0;
                    samplingPeriodMicroseconds = 200_000;

                    return NvidiaManagementLibraryResult.Success;
                }));

            native.Set("_getMemoryInfo", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetMemoryInfoDelegate(
                (NvidiaManagementLibraryDeviceHandle device, out NvidiaManagementLibraryMemoryInfo info) =>
                {
                    info = new NvidiaManagementLibraryMemoryInfo
                    {
                        Total = 24UL * 1024 * 1024 * 1024,
                        Used  = 6UL * 1024 * 1024 * 1024,
                        Free  = 18UL * 1024 * 1024 * 1024,
                    };

                    return NvidiaManagementLibraryResult.Success;
                }));

            native.Set("_getFanSpeed", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetFanSpeedDelegate(
                (NvidiaManagementLibraryDeviceHandle device, out uint percent) =>
                {
                    percent = 43;

                    return NvidiaManagementLibraryResult.Success;
                }));

            native.Set("_getFanSpeedV2", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetFanSpeedV2Delegate(
                (NvidiaManagementLibraryDeviceHandle device, uint fanIndex, out uint percent) =>
                {
                    percent = 40 + fanIndex * 5;

                    return NvidiaManagementLibraryResult.Success;
                }));

            native.Set("_getFanSpeedRPM", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetFanSpeedRPMDelegate(
                (NvidiaManagementLibraryDeviceHandle device, ref NvidiaManagementLibraryFanSpeedInfo fanSpeed) =>
                {
                    fanSpeed.Speed = 1200 + fanSpeed.Fan * 100;

                    return NvidiaManagementLibraryResult.Success;
                }));

            native.Set("_getNumFans", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetNumFansDelegate(
                (NvidiaManagementLibraryDeviceHandle device, out uint count) =>
                {
                    count = 2;

                    return NvidiaManagementLibraryResult.Success;
                }));

            native.Set("_getFanControlPolicy", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetFanControlPolicyDelegate(
                (NvidiaManagementLibraryDeviceHandle device, uint fanIndex, out NvidiaManagementLibraryFanControlPolicy policy) =>
                {
                    policy = fanIndex == 0 ? NvidiaManagementLibraryFanControlPolicy.Manual : NvidiaManagementLibraryFanControlPolicy.Automatic;

                    return NvidiaManagementLibraryResult.Success;
                }));

            native.Set("_setFanSpeed", new NvidiaManagementLibraryDelegates.NvidiaManagementLibrarySetFanSpeedDelegate(
                (NvidiaManagementLibraryDeviceHandle device, uint fanIndex, uint percent) => NvidiaManagementLibraryResult.Success));

            native.Set("_setDefaultFanSpeed", new NvidiaManagementLibraryDelegates.NvidiaManagementLibrarySetDefaultFanSpeedDelegate(
                (NvidiaManagementLibraryDeviceHandle device, uint fanIndex) => NvidiaManagementLibraryResult.Success));

            native.Set("_getPowerUsage", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetPowerUsageDelegate(
                (NvidiaManagementLibraryDeviceHandle device, out uint milliwatts) =>
                {
                    milliwatts = 285000;

                    return NvidiaManagementLibraryResult.Success;
                }));

            native.Set("_getPcieThroughput", new NvidiaManagementLibraryDelegates.NvidiaManagementLibraryGetPcieThroughputDelegate(
                (NvidiaManagementLibraryDeviceHandle device, NvidiaManagementLibraryPcieCounter counter, out uint throughput) =>
                {
                    throughput = counter == NvidiaManagementLibraryPcieCounter.RxBytes ? 2048U : 1024U;

                    return NvidiaManagementLibraryResult.Success;
                }));
        }

        private static GPUDeviceIdentity CreateIdentity()
        {
            return new GPUDeviceIdentity(
                0,
                0x10DE,
                0x2684,
                null,
                null,
                null,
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

        sealed class NvidiaManagementLibraryNativeScope : IDisposable
        {
            #region Fields

            readonly Dictionary<FieldInfo, object> _originalValues = new();

            #endregion

            #region Public

            public void Dispose()
            {
                foreach (var pair in _originalValues)
                {
                    pair.Key.SetValue(null, pair.Value);
                }
            }

            public void Set(string fieldName, object value)
            {
                var field = typeof(NvidiaManagementLibraryNativeMethods).GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Static);

                Assert.IsNotNull(field, fieldName);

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
