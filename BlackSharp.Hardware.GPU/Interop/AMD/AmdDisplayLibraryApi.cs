// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.AMD.Delegates;
using BlackSharp.Hardware.GPU.Interop.AMD.Enums;
using BlackSharp.Hardware.GPU.Interop.AMD.Structures;

namespace BlackSharp.Hardware.GPU.Interop.AMD
{
    /// <summary>
    /// Defines the AMD Display Library operations used by the sensor reader.
    /// </summary>
    internal abstract class AmdDisplayLibraryApi
    {
        /// <summary>
        /// Serializes acquisition and release of the process-wide ADL 1 context.
        /// </summary>
        private readonly object _legacySessionLock = new();

        /// <summary>
        /// Counts readers holding the process-wide ADL 1 context.
        /// </summary>
        private int _legacySessionUsers;

        /// <summary>
        /// Shares the process-wide ADL 1 context with another reader.
        /// </summary>
        /// <returns>Whether a legacy context was opened or already available.</returns>
        internal bool TryAcquireLegacySession()
        {
            lock (_legacySessionLock)
            {
                if (_legacySessionUsers == 0 && !IsOk(ADL_Main_Control_Create(MemoryAlloc, 1)))
                {
                    return false;
                }

                ++_legacySessionUsers;

                return true;
            }
        }

        /// <summary>
        /// Releases a reader's share of the ADL 1 context and closes it when unused.
        /// </summary>
        internal void ReleaseLegacySession()
        {
            lock (_legacySessionLock)
            {
                if (--_legacySessionUsers == 0)
                {
                    ADL_Main_Control_Destroy();
                }
            }
        }

        /// <summary>
        /// Gets the FanControlFlagUserDefinedSpeed value exposed by the AMD Display Library.
        /// </summary>
        public int FanControlFlagUserDefinedSpeed => AmdDisplayLibraryNativeMethods.FanControlFlagUserDefinedSpeed;

        /// <summary>
        /// Gets the FanControlSupportsPercentWrite value exposed by the AMD Display Library.
        /// </summary>
        public int FanControlSupportsPercentWrite => AmdDisplayLibraryNativeMethods.FanControlSupportsPercentWrite;

        /// <summary>
        /// Gets the FanSpeedTypePercent value exposed by the AMD Display Library.
        /// </summary>
        public int FanSpeedTypePercent => AmdDisplayLibraryNativeMethods.FanSpeedTypePercent;

        /// <summary>
        /// Gets the FanSpeedTypeRpm value exposed by the AMD Display Library.
        /// </summary>
        public int FanSpeedTypeRpm => AmdDisplayLibraryNativeMethods.FanSpeedTypeRpm;

        /// <summary>
        /// Gets the MaxAdapters value exposed by the AMD Display Library.
        /// </summary>
        public int MaxAdapters => AmdDisplayLibraryNativeMethods.MaxAdapters;

        /// <summary>
        /// Gets the MaxPmLogSensors value exposed by the AMD Display Library.
        /// </summary>
        public int MaxPmLogSensors => AmdDisplayLibraryNativeMethods.MaxPmLogSensors;

        /// <summary>
        /// Gets the MemoryAlloc value exposed by the AMD Display Library.
        /// </summary>
        public AmdDisplayLibraryDelegates.AmdDisplayLibraryMemoryAllocDelegate MemoryAlloc => AmdDisplayLibraryNativeMethods.MemoryAlloc;

        /// <summary>
        /// Gets the VendorID value exposed by the AMD Display Library.
        /// </summary>
        public int VendorID => AmdDisplayLibraryNativeMethods.VendorID;

        /// <summary>
        /// Determines whether an AMD Display Library status indicates success.
        /// </summary>
        public bool IsOk(AmdDisplayLibraryStatus status) => AmdDisplayLibraryNativeMethods.IsOk(status);

        /// <summary>
        /// Determines whether an AMD GPU family uses PMLog telemetry.
        /// </summary>
        public bool UsesPmLog(int familyID) => AmdDisplayLibraryNativeMethods.UsesPmLog(familyID);

        /// <summary>
        /// Executes the ADL_Overdrive5_FanSpeed_Get AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL_Overdrive5_FanSpeed_Get(int adapterIndex, int thermalControllerIndex, ref AmdDisplayLibraryFanSpeedValue fanSpeedValue);

        /// <summary>
        /// Initializes the process-wide AMD Display Library context.
        /// </summary>
        /// <param name="callback">The allocator for native results.</param>
        /// <param name="connectedAdapters">Whether to enumerate only connected adapters.</param>
        /// <returns>The AMD Display Library status.</returns>
        public abstract AmdDisplayLibraryStatus ADL_Main_Control_Create(AmdDisplayLibraryDelegates.AmdDisplayLibraryMemoryAllocDelegate callback, int connectedAdapters);

        /// <summary>
        /// Releases the process-wide AMD Display Library context.
        /// </summary>
        /// <returns>The AMD Display Library status.</returns>
        public abstract AmdDisplayLibraryStatus ADL_Main_Control_Destroy();

        /// <summary>
        /// Reads the adapter count from the process-wide context.
        /// </summary>
        /// <param name="adapterCount">Receives the number of adapters.</param>
        /// <returns>The AMD Display Library status.</returns>
        public abstract AmdDisplayLibraryStatus ADL_Adapter_NumberOfAdapters_Get(ref int adapterCount);

        /// <summary>
        /// Reads the adapter's Overdrive 5 clocks and activity.
        /// </summary>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="activity">Supplies its size and receives the native clock and activity values.</param>
        /// <returns>The AMD Display Library status.</returns>
        public abstract AmdDisplayLibraryStatus ADL_Overdrive5_CurrentActivity_Get(int adapterIndex, ref AmdDisplayLibraryActivity activity);

        /// <summary>
        /// Reads the Overdrive 5 thermal controller temperature.
        /// </summary>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="thermalControllerIndex">The thermal controller index within the adapter.</param>
        /// <param name="temperature">Supplies its size and receives the temperature in millidegrees Celsius.</param>
        /// <returns>The AMD Display Library status.</returns>
        public abstract AmdDisplayLibraryStatus ADL_Overdrive5_Temperature_Get(int adapterIndex, int thermalControllerIndex, ref AmdDisplayLibraryTemperature temperature);

        /// <summary>
        /// Reads adapters from the process-wide ADL 1 context.
        /// </summary>
        /// <param name="info">Receives the enumerated adapter descriptors.</param>
        /// <returns>The AMD Display Library status.</returns>
        public abstract AmdDisplayLibraryStatus GetLegacyAdapterInfo(AmdDisplayLibraryAdapterInfo[] info);

        /// <summary>
        /// Executes the ADL_Overdrive5_FanSpeed_Set AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL_Overdrive5_FanSpeed_Set(int adapterIndex, int thermalControllerIndex, ref AmdDisplayLibraryFanSpeedValue fanSpeedValue);

        /// <summary>
        /// Executes the ADL_Overdrive5_FanSpeedInfo_Get AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL_Overdrive5_FanSpeedInfo_Get(int adapterIndex, int thermalControllerIndex, ref AmdDisplayLibraryFanSpeedInfo fanSpeedInfo);

        /// <summary>
        /// Executes the ADL_Overdrive5_FanSpeedToDefault_Set AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL_Overdrive5_FanSpeedToDefault_Set(int adapterIndex, int thermalControllerIndex);

        /// <summary>
        /// Executes the ADL_Overdrive6_FanSpeed_Get AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL_Overdrive6_FanSpeed_Get(int adapterIndex, ref AmdDisplayLibraryOverdrive6FanSpeedValue fanSpeedValue);

        /// <summary>
        /// Executes the ADL_Overdrive6_FanSpeed_Reset AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL_Overdrive6_FanSpeed_Reset(int adapterIndex);

        /// <summary>
        /// Executes the ADL_Overdrive6_FanSpeed_Set AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL_Overdrive6_FanSpeed_Set(int adapterIndex, ref AmdDisplayLibraryOverdrive6FanSpeedValue fanSpeedValue);

        /// <summary>
        /// Executes the ADL_Overdrive6_Temperature_Get AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL_Overdrive6_Temperature_Get(int adapterIndex, ref int temperature);

        /// <summary>
        /// Executes the ADL2_Adapter_DedicatedVRAMUsage_Get AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL2_Adapter_DedicatedVRAMUsage_Get(IntPtr context, int adapterIndex, out int vramUsageInMB);

        /// <summary>
        /// Executes the ADL2_Adapter_MemoryInfoX4_Get AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL2_Adapter_MemoryInfoX4_Get(IntPtr context, int adapterIndex, out AmdDisplayLibraryMemoryInfo memoryInfo);

        /// <summary>
        /// Executes the ADL2_Adapter_NumberOfAdapters_Get AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL2_Adapter_NumberOfAdapters_Get(IntPtr context, ref int numAdapters);

        /// <summary>
        /// Executes the ADL2_Adapter_PMLog_Start AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL2_Adapter_PMLog_Start(IntPtr context, int adapterIndex, ref AmdDisplayLibraryPmLogStartInput startInput, ref AmdDisplayLibraryPmLogStartOutput startOutput, uint device);

        /// <summary>
        /// Executes the ADL2_Adapter_PMLog_Stop AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL2_Adapter_PMLog_Stop(IntPtr context, int adapterIndex, uint device);

        /// <summary>
        /// Executes the ADL2_Adapter_PMLog_Support_Get AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL2_Adapter_PMLog_Support_Get(IntPtr context, int adapterIndex, ref AmdDisplayLibraryPmLogSupportInfo supportInfo);

        /// <summary>
        /// Executes the ADL2_Device_PMLog_Device_Create AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL2_Device_PMLog_Device_Create(IntPtr context, int adapterIndex, ref uint device);

        /// <summary>
        /// Executes the ADL2_Device_PMLog_Device_Destroy AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL2_Device_PMLog_Device_Destroy(IntPtr context, uint device);

        /// <summary>
        /// Executes the ADL2_GcnAsicInfo_Get AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL2_GcnAsicInfo_Get(IntPtr context, int adapterIndex, ref AmdDisplayLibraryGcnInfo gcnInfo);

        /// <summary>
        /// Executes the ADL2_Main_Control_Create AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL2_Main_Control_Create(AmdDisplayLibraryDelegates.AmdDisplayLibraryMemoryAllocDelegate callback, int connectedAdapters, ref IntPtr context);

        /// <summary>
        /// Executes the ADL2_Main_Control_Destroy AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL2_Main_Control_Destroy(IntPtr context);

        /// <summary>
        /// Executes the ADL2_New_QueryPMLogData_Get AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL2_New_QueryPMLogData_Get(IntPtr context, int adapterIndex, ref AmdDisplayLibraryPmLogDataOutput output);

        /// <summary>
        /// Executes the ADL2_Overdrive_Caps AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL2_Overdrive_Caps(IntPtr context, int adapterIndex, ref int supported, ref int enabled, ref int version);

        /// <summary>
        /// Executes the ADL2_Overdrive5_CurrentActivity_Get AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL2_Overdrive5_CurrentActivity_Get(IntPtr context, int adapterIndex, ref AmdDisplayLibraryActivity activity);

        /// <summary>
        /// Executes the ADL2_Overdrive5_FanSpeed_Get AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL2_Overdrive5_FanSpeed_Get(IntPtr context, int adapterIndex, int thermalControllerIndex, ref AmdDisplayLibraryFanSpeedValue fanSpeedValue);

        /// <summary>
        /// Executes the ADL2_Overdrive5_FanSpeed_Set AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL2_Overdrive5_FanSpeed_Set(IntPtr context, int adapterIndex, int thermalControllerIndex, ref AmdDisplayLibraryFanSpeedValue fanSpeedValue);

        /// <summary>
        /// Executes the ADL2_Overdrive5_FanSpeedInfo_Get AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL2_Overdrive5_FanSpeedInfo_Get(IntPtr context, int adapterIndex, int thermalControllerIndex, ref AmdDisplayLibraryFanSpeedInfo fanSpeedInfo);

        /// <summary>
        /// Executes the ADL2_Overdrive5_FanSpeedToDefault_Set AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL2_Overdrive5_FanSpeedToDefault_Set(IntPtr context, int adapterIndex, int thermalControllerIndex);

        /// <summary>
        /// Executes the ADL2_Overdrive5_Temperature_Get AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL2_Overdrive5_Temperature_Get(IntPtr context, int adapterIndex, int thermalControllerIndex, ref AmdDisplayLibraryTemperature temperature);

        /// <summary>
        /// Executes the ADL2_Overdrive6_CurrentPower_Get AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL2_Overdrive6_CurrentPower_Get(IntPtr context, int adapterIndex, AmdDisplayLibraryPowerType powerType, ref int currentValue);

        /// <summary>
        /// Executes the ADL2_OverdriveN_PerformanceStatus_Get AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL2_OverdriveN_PerformanceStatus_Get(IntPtr context, int adapterIndex, out AmdDisplayLibraryPerformanceStatus performanceStatus);

        /// <summary>
        /// Executes the ADL2_OverdriveN_Temperature_Get AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus ADL2_OverdriveN_Temperature_Get(IntPtr context, int adapterIndex, AmdDisplayLibraryTemperatureType temperatureType, ref int temperature);

        /// <summary>
        /// Executes the GetAdapterInfo AMD Display Library operation.
        /// </summary>
        public abstract AmdDisplayLibraryStatus GetAdapterInfo(IntPtr context, AmdDisplayLibraryAdapterInfo[] info);
    }
}
