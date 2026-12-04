// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.GPU.Interop.AMD;
using BlackSharp.Hardware.GPU.Interop.AMD.Delegates;
using BlackSharp.Hardware.GPU.Interop.AMD.Enums;
using BlackSharp.Hardware.GPU.Interop.AMD.Structures;
using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Sensors;
using BlackSharp.Hardware.GPU.Sensors.AMD;

namespace BlackSharp.Hardware.GPU.Tests.Sensors.AMD
{
    /// <summary>
    /// Verifies AMD telemetry and fan control through a deterministic ADL boundary.
    /// </summary>
    [TestClass]
    public sealed class AmdGPUSensorReaderTests
    {
        #region Public

        /// <summary>
        /// Verifies successful initialization, telemetry, fan control, cleanup, and rediscovery.
        /// </summary>
        [TestMethod]
        public void ReaderProcessesCompleteADLSnapshotAndFanControl()
        {
            // Arrange
            var api      = new ScriptedAmdDisplayLibraryApi();
            var identity = CreateIdentity();
            var reader   = new AmdGPUSensorReader(identity, api);

            // Act and assert
            var snapshot = reader.Read(0);

            Assert.IsTrue(snapshot.HasAnyValue);

            Assert.AreEqual("Scripted AMD GPU", snapshot.DeviceName           );
            Assert.AreEqual(512.0             , snapshot.DedicatedMemoryUsedMB);

            Assert.IsTrue(snapshot.MemoryLoad.HasValue);
            Assert.IsTrue(snapshot.CoreTemperature.HasValue);
            Assert.IsTrue(snapshot.CoreClock.HasValue);
            Assert.IsTrue(snapshot.PackagePower.HasValue);

            Assert.IsNotEmpty(snapshot.Fans);

            var controls = reader.GetFanControls("gpu/amd", index => "fan/" + index, true);

            Assert.HasCount(1, controls);

            Assert.AreEqual(FanControlMode.ManualDuty, controls[0].CurrentMode);

            Assert.IsTrue(reader.TrySetManualFanDutyPercent(controls[0], 125));
            Assert.IsTrue(reader.TrySetAutomaticFanControl(controls[0]));

            var readOnlyControls = reader.GetFanControls("gpu/amd", index => "fan/" + index, false);

            Assert.HasCount(1, readOnlyControls);

            Assert.IsFalse(reader.TrySetManualFanDutyPercent(readOnlyControls[0], 50));
            Assert.IsFalse(reader.TrySetAutomaticFanControl(readOnlyControls[0]));
            Assert.IsFalse(reader.TrySetManualFanDutyPercent(null, 50));
            Assert.IsFalse(reader.TrySetAutomaticFanControl(null));

            ((IGPUVendorApiRecovery)reader).PrepareForRediscovery();
            reader.Dispose();
            reader.Dispose();

            Assert.IsFalse(reader.Read(0).HasAnyValue);

            Assert.IsEmpty(reader.GetFanControls("gpu/amd", _ => string.Empty, true));

            ((IGPUVendorApiRecovery)reader).PrepareForRediscovery();

            Assert.IsTrue(api.DestroyCount > 0);
        }

        /// <summary>
        /// Verifies that a failed ADL initialization can recover during rediscovery.
        /// </summary>
        [TestMethod]
        public void ReaderRecoversAfterInitializationFailure()
        {
            // Arrange
            var api = new ScriptedAmdDisplayLibraryApi { FailInitialization = true };

            using var reader = new AmdGPUSensorReader(CreateIdentity(), api);

            // Act and assert
            Assert.IsFalse(reader.Read(0).HasAnyValue);

            Assert.IsEmpty(reader.GetFanControls("gpu/amd", _ => string.Empty, true));

            api.FailInitialization = false;
            ((IGPUVendorApiRecovery)reader).PrepareForRediscovery();

            Assert.IsTrue(reader.Read(0).HasAnyValue);
        }

        /// <summary>
        /// Verifies repeated total telemetry loss requests a fresh ADL session during rediscovery.
        /// </summary>
        [TestMethod]
        public void ReaderRecoversAfterRepeatedEmptySamples()
        {
            // Arrange
            var api = new ScriptedAmdDisplayLibraryApi();

            using var reader = new AmdGPUSensorReader(CreateIdentity(), api);

            // Act and assert
            Assert.IsTrue(reader.Read(0).HasAnyValue);

            api.SuppressTelemetry = true;

            Assert.IsFalse(reader.Read(0).HasAnyValue);
            Assert.IsFalse(reader.Read(0).HasAnyValue);

            int destroyCount = api.DestroyCount;
            ((IGPUVendorApiRecovery)reader).PrepareForRediscovery();

            Assert.IsTrue(api.DestroyCount > destroyCount);
        }

        /// <summary>
        /// Verifies constructor argument validation.
        /// </summary>
        [TestMethod]
        public void ReaderValidatesConstructorArguments()
        {
            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new AmdGPUSensorReader(null, new ScriptedAmdDisplayLibraryApi()));
            Assert.ThrowsExactly<ArgumentNullException>(() => new AmdGPUSensorReader(CreateIdentity(), null));
        }

        /// <summary>
        /// Verifies read-only Overdrive 5 telemetry and a shared ADL 1 lifetime when ADL 2 is unavailable.
        /// </summary>
        [TestMethod]
        public void ReaderUsesADL1WhenADL2IsMissing()
        {
            // Arrange
            var api = new ScriptedAmdDisplayLibraryApi { LegacyOnly = true };

            using var first  = new AmdGPUSensorReader(CreateIdentity(), api);
            using var second = new AmdGPUSensorReader(CreateIdentity(), api);

            // Act
            var snapshot = first.Read(0);
            var controls = first.GetFanControls("gpu/amd", index => "fan/" + index, true);

            first.Dispose();

            int destroyCountWhileInUse = api.LegacyDestroyCount;
            var secondSnapshot        = second.Read(0);

            second.Dispose();

            // Assert
            Assert.AreEqual(49.125, snapshot.CoreTemperature);
            Assert.AreEqual(650.0 , snapshot.CoreClock      );
            Assert.AreEqual(800.0 , snapshot.MemoryClock    );

            Assert.HasCount(1, snapshot.Fans);

            Assert.AreEqual(37.0, snapshot.Fans[0].Duty);

            Assert.IsNull(snapshot.Fans[0].Rpm);

            Assert.IsEmpty(controls);

            Assert.IsTrue(secondSnapshot.HasAnyValue);

            Assert.AreEqual(0, destroyCountWhileInUse);
            Assert.AreEqual(1, api.LegacyCreateCount  );
            Assert.AreEqual(1, api.LegacyDestroyCount );
            Assert.AreEqual(0, api.DestroyCount       );
        }

        /// <summary>
        /// Verifies that a matching Windows path cannot override a different PCI address.
        /// </summary>
        [TestMethod]
        public void ReaderRejectsAnADL1AdapterAtADifferentPCIAddress()
        {
            // Arrange
            var api = new ScriptedAmdDisplayLibraryApi
            {
                LegacyOnly               = true,
                LegacyAdapterPCIMismatch = true,
            };

            using var reader = new AmdGPUSensorReader(CreateIdentity(), api);

            // Act
            var snapshot = reader.Read(0);

            // Assert
            Assert.IsFalse(snapshot.HasAnyValue);

            Assert.AreEqual(1, api.LegacyCreateCount );
            Assert.AreEqual(1, api.LegacyDestroyCount);
        }

        /// <summary>
        /// Verifies that missing ADL 2 Overdrive 5 exports fall back to the separately matched ADL 1 adapter.
        /// </summary>
        [TestMethod]
        public void ReaderUsesADL1ForMissingADL2Overdrive5Exports()
        {
            // Arrange
            var api = new ScriptedAmdDisplayLibraryApi { MissingADL2Overdrive5 = true };

            using var reader = new AmdGPUSensorReader(CreateIdentity(), api);

            // Act
            var snapshot = reader.Read(0);

            // Assert
            Assert.AreEqual(49.125, snapshot.CoreTemperature);
            Assert.AreEqual(650.0 , snapshot.CoreClock      );
            Assert.AreEqual(800.0 , snapshot.MemoryClock    );

            Assert.HasCount(1, snapshot.Fans);

            Assert.AreEqual(37.0, snapshot.Fans[0].Duty);

            Assert.IsNull(snapshot.Fans[0].Rpm);
        }

        #endregion

        #region Private

        private static GPUDeviceIdentity CreateIdentity()
        {
            return new GPUDeviceIdentity(
                0,
                0x1002,
                0x744C,
                0x1002,
                0x0B36,
                1,
                new GPUPciAddress(0, 1, 2, 0),
                "PCI\\VEN_1002&DEV_744C",
                "AMD GPU",
                "AMD GPU",
                "AMD",
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                new GPURegistryData());
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Supplies scripted adapter indices and telemetry for both ADL versions.
        /// </summary>
        private sealed class ScriptedAmdDisplayLibraryApi : AmdDisplayLibraryApi
        {
            #region Fields

            /// <summary>
            /// Identifies the adapter in the fake ADL 1 context.
            /// </summary>
            private const int LegacyAdapterIndex = 7;

            static readonly AmdDisplayLibraryStatus s_failure = (AmdDisplayLibraryStatus)(-1);

            #endregion

            #region Properties

            public int DestroyCount { get; private set; }

            public bool FailInitialization { get; set; }

            public bool SuppressTelemetry { get; set; }

            /// <summary>
            /// Gets the number of successful ADL 1 context creations.
            /// </summary>
            public int LegacyCreateCount { get; private set; }

            /// <summary>
            /// Gets the number of ADL 1 context destructions.
            /// </summary>
            public int LegacyDestroyCount { get; private set; }

            /// <summary>
            /// Gets or sets whether the fake ADL 1 adapter is on a different PCI bus.
            /// </summary>
            public bool LegacyAdapterPCIMismatch { get; set; }

            /// <summary>
            /// Gets or sets whether the ADL 2 initialization export is unavailable.
            /// </summary>
            public bool LegacyOnly { get; set; }

            /// <summary>
            /// Gets or sets whether ADL 2 reports Overdrive 5.
            /// </summary>
            public bool MissingADL2Overdrive5 { get; set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public override AmdDisplayLibraryStatus ADL_Main_Control_Create(AmdDisplayLibraryDelegates.AmdDisplayLibraryMemoryAllocDelegate callback, int connectedAdapters)
            {
                if (!LegacyOnly && !MissingADL2Overdrive5)
                {
                    return s_failure;
                }

                ++LegacyCreateCount;

                return AmdDisplayLibraryStatus.Ok;
            }

            /// <inheritdoc/>
            public override AmdDisplayLibraryStatus ADL_Main_Control_Destroy()
            {
                ++LegacyDestroyCount;

                return AmdDisplayLibraryStatus.Ok;
            }

            /// <inheritdoc/>
            public override AmdDisplayLibraryStatus ADL_Adapter_NumberOfAdapters_Get(ref int adapterCount)
            {
                adapterCount = 1;

                return AmdDisplayLibraryStatus.Ok;
            }

            /// <inheritdoc/>
            public override AmdDisplayLibraryStatus GetLegacyAdapterInfo(AmdDisplayLibraryAdapterInfo[] info)
            {
                var status = GetAdapterInfo(IntPtr.Zero, info);

                info[0].AdapterIndex = LegacyAdapterIndex;

                if (LegacyAdapterPCIMismatch)
                {
                    info[0].BusNumber = 2;
                }

                return status;
            }

            /// <inheritdoc/>
            public override AmdDisplayLibraryStatus ADL_Overdrive5_CurrentActivity_Get(int adapterIndex, ref AmdDisplayLibraryActivity activity)
            {
                if (adapterIndex != LegacyAdapterIndex || activity.Size <= 0)
                {
                    return s_failure;
                }

                activity.EngineClock = 65000;
                activity.MemoryClock = 80000;

                return AmdDisplayLibraryStatus.Ok;
            }

            /// <inheritdoc/>
            public override AmdDisplayLibraryStatus ADL_Overdrive5_Temperature_Get(int adapterIndex, int thermalControllerIndex, ref AmdDisplayLibraryTemperature temperature)
            {
                if (adapterIndex != LegacyAdapterIndex || thermalControllerIndex != 0 || temperature.Size <= 0)
                {
                    return s_failure;
                }

                temperature.Temperature = 49125;

                return AmdDisplayLibraryStatus.Ok;
            }

            public override AmdDisplayLibraryStatus ADL2_Main_Control_Create(AmdDisplayLibraryDelegates.AmdDisplayLibraryMemoryAllocDelegate callback, int connectedAdapters, ref IntPtr context)
            {
                if (LegacyOnly)
                {
                    throw new EntryPointNotFoundException();
                }

                context = FailInitialization ? IntPtr.Zero : new IntPtr(1);

                return FailInitialization ? s_failure : AmdDisplayLibraryStatus.Ok;
            }

            public override AmdDisplayLibraryStatus ADL2_Main_Control_Destroy(IntPtr context)
            {
                ++DestroyCount;

                return AmdDisplayLibraryStatus.Ok;
            }

            public override AmdDisplayLibraryStatus ADL2_Adapter_NumberOfAdapters_Get(IntPtr context, ref int numAdapters)
            {
                numAdapters = 1;

                return AmdDisplayLibraryStatus.Ok;
            }

            public override AmdDisplayLibraryStatus GetAdapterInfo(IntPtr context, AmdDisplayLibraryAdapterInfo[] info)
            {
                info[0] = new AmdDisplayLibraryAdapterInfo
                {
                    AdapterIndex   = 0,
                    AdapterName    = "Scripted AMD GPU",
                    BusNumber      = 1,
                    DeviceNumber   = 2,
                    FunctionNumber = 0,
                    VendorID       = 0x1002,
                    Present        = 1,
                    Exist          = 1,
                    PNPString      = "PCI\\VEN_1002&DEV_744C",
                };

                return AmdDisplayLibraryStatus.Ok;
            }

            public override AmdDisplayLibraryStatus ADL2_GcnAsicInfo_Get(IntPtr context, int adapterIndex, ref AmdDisplayLibraryGcnInfo gcnInfo)
            {
                if (MissingADL2Overdrive5)
                {
                    return s_failure;
                }

                gcnInfo.FamilyID = 141;

                return AmdDisplayLibraryStatus.Ok;
            }

            public override AmdDisplayLibraryStatus ADL2_Overdrive_Caps(IntPtr context, int adapterIndex, ref int supported, ref int enabled, ref int version)
            {
                supported = 1;
                enabled   = 1;
                version   = MissingADL2Overdrive5 ? 5 : 8;

                return AmdDisplayLibraryStatus.Ok;
            }

            public override AmdDisplayLibraryStatus ADL2_Device_PMLog_Device_Create(IntPtr context, int adapterIndex, ref uint device)
            {
                device = 1;

                return AmdDisplayLibraryStatus.Ok;
            }

            public override AmdDisplayLibraryStatus ADL2_Adapter_PMLog_Support_Get(IntPtr context, int adapterIndex, ref AmdDisplayLibraryPmLogSupportInfo supportInfo)
            {
                var sensors = ((AmdDisplayLibraryPmLogSensor[])Enum.GetValues(typeof(AmdDisplayLibraryPmLogSensor)))
                    .Where(sensor => sensor != AmdDisplayLibraryPmLogSensor.MaxTypes)
                    .Select(sensor => (ushort)sensor)
                    .ToArray();

                Array.Copy(sensors, supportInfo.Sensors, sensors.Length);
                supportInfo.Sensors[sensors.Length] = (ushort)AmdDisplayLibraryPmLogSensor.MaxTypes;

                return AmdDisplayLibraryStatus.Ok;
            }

            public override AmdDisplayLibraryStatus ADL2_Adapter_PMLog_Start(IntPtr context, int adapterIndex, ref AmdDisplayLibraryPmLogStartInput startInput, ref AmdDisplayLibraryPmLogStartOutput startOutput, uint device)
            {
                return AmdDisplayLibraryStatus.Ok;
            }

            public override AmdDisplayLibraryStatus ADL2_New_QueryPMLogData_Get(IntPtr context, int adapterIndex, ref AmdDisplayLibraryPmLogDataOutput output)
            {
                if (SuppressTelemetry || MissingADL2Overdrive5)
                {
                    return s_failure;
                }

                foreach (var sensor in (AmdDisplayLibraryPmLogSensor[])Enum.GetValues(typeof(AmdDisplayLibraryPmLogSensor)))
                {
                    int index = (int)sensor;

                    if (index > 0 && index < output.Sensors.Length)
                    {
                        output.Sensors[index].Supported = 1;
                        output.Sensors[index].Value     = sensor == AmdDisplayLibraryPmLogSensor.FanRpm ? 1200 : 50;
                    }
                }

                return AmdDisplayLibraryStatus.Ok;
            }

            public override AmdDisplayLibraryStatus ADL2_Adapter_DedicatedVRAMUsage_Get(IntPtr context, int adapterIndex, out int vramUsageInMB)
            {
                vramUsageInMB = 512;

                return SuppressTelemetry ? s_failure : AmdDisplayLibraryStatus.Ok;
            }

            public override AmdDisplayLibraryStatus ADL2_Adapter_MemoryInfoX4_Get(IntPtr context, int adapterIndex, out AmdDisplayLibraryMemoryInfo memoryInfo)
            {
                memoryInfo = new AmdDisplayLibraryMemoryInfo { MemorySize = 1024L * 1024 * 1024 };

                return AmdDisplayLibraryStatus.Ok;
            }

            public override AmdDisplayLibraryStatus ADL2_Overdrive5_CurrentActivity_Get(IntPtr context, int adapterIndex, ref AmdDisplayLibraryActivity activity)
            {
                if (MissingADL2Overdrive5)
                {
                    throw new EntryPointNotFoundException();
                }

                if (SuppressTelemetry)
                {
                    return s_failure;
                }

                activity.EngineClock     = 200000;
                activity.MemoryClock     = 100000;
                activity.Vddc            = 1000;
                activity.ActivityPercent = 70;

                return AmdDisplayLibraryStatus.Ok;
            }

            public override AmdDisplayLibraryStatus ADL2_Overdrive5_Temperature_Get(IntPtr context, int adapterIndex, int thermalControllerIndex, ref AmdDisplayLibraryTemperature temperature)
            {
                if (MissingADL2Overdrive5)
                {
                    throw new EntryPointNotFoundException();
                }

                temperature.Temperature = 55000;

                return SuppressTelemetry ? s_failure : AmdDisplayLibraryStatus.Ok;
            }

            public override AmdDisplayLibraryStatus ADL_Overdrive6_Temperature_Get(int adapterIndex, ref int temperature)
            {
                temperature = 56000;

                return SuppressTelemetry || MissingADL2Overdrive5 ? s_failure : AmdDisplayLibraryStatus.Ok;
            }

            public override AmdDisplayLibraryStatus ADL2_OverdriveN_PerformanceStatus_Get(IntPtr context, int adapterIndex, out AmdDisplayLibraryPerformanceStatus performanceStatus)
            {
                performanceStatus = new AmdDisplayLibraryPerformanceStatus
                {
                    GfxClock           = 2100,
                    MemoryClock        = 1100,
                    DcefClock          = 900,
                    GpuActivityPercent = 75,
                    Vddc               = 1050,
                };

                return SuppressTelemetry || MissingADL2Overdrive5 ? s_failure : AmdDisplayLibraryStatus.Ok;
            }

            public override AmdDisplayLibraryStatus ADL2_OverdriveN_Temperature_Get(IntPtr context, int adapterIndex, AmdDisplayLibraryTemperatureType temperatureType, ref int temperature)
            {
                temperature = temperatureType == AmdDisplayLibraryTemperatureType.Edge ? 57000 : 58;

                return SuppressTelemetry || MissingADL2Overdrive5 ? s_failure : AmdDisplayLibraryStatus.Ok;
            }

            public override AmdDisplayLibraryStatus ADL2_Overdrive6_CurrentPower_Get(IntPtr context, int adapterIndex, AmdDisplayLibraryPowerType powerType, ref int currentValue)
            {
                currentValue = 25600;

                return SuppressTelemetry ? s_failure : AmdDisplayLibraryStatus.Ok;
            }

            public override AmdDisplayLibraryStatus ADL_Overdrive5_FanSpeed_Get(int adapterIndex, int thermalControllerIndex, ref AmdDisplayLibraryFanSpeedValue fanSpeedValue)
            {
                if (SuppressTelemetry)
                {
                    return s_failure;
                }

                if (LegacyOnly || MissingADL2Overdrive5)
                {
                    if (adapterIndex != LegacyAdapterIndex || thermalControllerIndex != 0 || fanSpeedValue.Size <= 0
                     || fanSpeedValue.SpeedType != AmdDisplayLibraryNativeMethods.FanSpeedTypePercent)
                    {
                        return s_failure;
                    }

                    fanSpeedValue.FanSpeed = 37;

                    return AmdDisplayLibraryStatus.Ok;
                }

                fanSpeedValue.FanSpeed = fanSpeedValue.SpeedType == AmdDisplayLibraryNativeMethods.FanSpeedTypeRpm ? 1250 : 45;
                fanSpeedValue.Flags    = AmdDisplayLibraryNativeMethods.FanControlFlagUserDefinedSpeed;

                return AmdDisplayLibraryStatus.Ok;
            }

            public override AmdDisplayLibraryStatus ADL2_Overdrive5_FanSpeed_Get(IntPtr context, int adapterIndex, int thermalControllerIndex, ref AmdDisplayLibraryFanSpeedValue fanSpeedValue)
            {
                if (MissingADL2Overdrive5)
                {
                    throw new EntryPointNotFoundException();
                }

                return ADL_Overdrive5_FanSpeed_Get(adapterIndex, thermalControllerIndex, ref fanSpeedValue);
            }

            public override AmdDisplayLibraryStatus ADL_Overdrive5_FanSpeedInfo_Get(int adapterIndex, int thermalControllerIndex, ref AmdDisplayLibraryFanSpeedInfo fanSpeedInfo)
            {
                fanSpeedInfo.Flags      = AmdDisplayLibraryNativeMethods.FanControlSupportsPercentWrite;
                fanSpeedInfo.MinPercent = 20;
                fanSpeedInfo.MaxPercent = 100;

                return AmdDisplayLibraryStatus.Ok;
            }

            public override AmdDisplayLibraryStatus ADL2_Overdrive5_FanSpeedInfo_Get(IntPtr context, int adapterIndex, int thermalControllerIndex, ref AmdDisplayLibraryFanSpeedInfo fanSpeedInfo)
            {
                return ADL_Overdrive5_FanSpeedInfo_Get(adapterIndex, thermalControllerIndex, ref fanSpeedInfo);
            }

            public override AmdDisplayLibraryStatus ADL_Overdrive6_FanSpeed_Get(int adapterIndex, ref AmdDisplayLibraryOverdrive6FanSpeedValue fanSpeedValue)
            {
                if (SuppressTelemetry || MissingADL2Overdrive5)
                {
                    return s_failure;
                }

                fanSpeedValue.SpeedType       = AmdDisplayLibraryNativeMethods.FanSpeedTypeRpm | AmdDisplayLibraryNativeMethods.FanSpeedTypePercent;
                fanSpeedValue.FanSpeedRpm     = 1300;
                fanSpeedValue.FanSpeedPercent = 50;

                return AmdDisplayLibraryStatus.Ok;
            }

            public override AmdDisplayLibraryStatus ADL_Overdrive5_FanSpeed_Set(int adapterIndex, int thermalControllerIndex, ref AmdDisplayLibraryFanSpeedValue fanSpeedValue) => AmdDisplayLibraryStatus.Ok;

            public override AmdDisplayLibraryStatus ADL2_Overdrive5_FanSpeed_Set(IntPtr context, int adapterIndex, int thermalControllerIndex, ref AmdDisplayLibraryFanSpeedValue fanSpeedValue) => AmdDisplayLibraryStatus.Ok;

            public override AmdDisplayLibraryStatus ADL_Overdrive5_FanSpeedToDefault_Set(int adapterIndex, int thermalControllerIndex) => AmdDisplayLibraryStatus.Ok;

            public override AmdDisplayLibraryStatus ADL2_Overdrive5_FanSpeedToDefault_Set(IntPtr context, int adapterIndex, int thermalControllerIndex) => AmdDisplayLibraryStatus.Ok;

            public override AmdDisplayLibraryStatus ADL_Overdrive6_FanSpeed_Reset(int adapterIndex) => AmdDisplayLibraryStatus.Ok;

            public override AmdDisplayLibraryStatus ADL_Overdrive6_FanSpeed_Set(int adapterIndex, ref AmdDisplayLibraryOverdrive6FanSpeedValue fanSpeedValue) => AmdDisplayLibraryStatus.Ok;

            public override AmdDisplayLibraryStatus ADL2_Adapter_PMLog_Stop(IntPtr context, int adapterIndex, uint device) => AmdDisplayLibraryStatus.Ok;

            public override AmdDisplayLibraryStatus ADL2_Device_PMLog_Device_Destroy(IntPtr context, uint device) => AmdDisplayLibraryStatus.Ok;

            #endregion
        }

        #endregion
    }
}
