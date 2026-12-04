// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.AMD.Delegates;
using BlackSharp.Hardware.GPU.Interop.AMD.Enums;
using BlackSharp.Hardware.GPU.Interop.AMD.Structures;
using System.Diagnostics.CodeAnalysis;

namespace BlackSharp.Hardware.GPU.Interop.AMD
{
    /// <summary>
    /// Forwards AMD Display Library operations to the platform-native implementation.
    /// </summary>
    [ExcludeFromCodeCoverage]
    internal sealed class NativeAmdDisplayLibraryApi : AmdDisplayLibraryApi
    {
        /// <summary>
        /// Gets the shared native AMD Display Library API adapter.
        /// </summary>
        internal static readonly NativeAmdDisplayLibraryApi Instance = new();

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL_Main_Control_Create(AmdDisplayLibraryDelegates.AmdDisplayLibraryMemoryAllocDelegate callback, int connectedAdapters) => AmdDisplayLibraryNativeMethods.ADL_Main_Control_Create(callback, connectedAdapters);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL_Main_Control_Destroy() => AmdDisplayLibraryNativeMethods.ADL_Main_Control_Destroy();

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL_Adapter_NumberOfAdapters_Get(ref int adapterCount) => AmdDisplayLibraryNativeMethods.ADL_Adapter_NumberOfAdapters_Get(ref adapterCount);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL_Overdrive5_CurrentActivity_Get(int adapterIndex, ref AmdDisplayLibraryActivity activity) => AmdDisplayLibraryNativeMethods.ADL_Overdrive5_CurrentActivity_Get(adapterIndex, ref activity);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL_Overdrive5_Temperature_Get(int adapterIndex, int thermalControllerIndex, ref AmdDisplayLibraryTemperature temperature) => AmdDisplayLibraryNativeMethods.ADL_Overdrive5_Temperature_Get(adapterIndex, thermalControllerIndex, ref temperature);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus GetLegacyAdapterInfo(AmdDisplayLibraryAdapterInfo[] info) => AmdDisplayLibraryNativeMethods.GetAdapterInfo(IntPtr.Zero, info);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL_Overdrive5_FanSpeed_Get(int adapterIndex, int thermalControllerIndex, ref AmdDisplayLibraryFanSpeedValue fanSpeedValue) => AmdDisplayLibraryNativeMethods.ADL_Overdrive5_FanSpeed_Get(adapterIndex, thermalControllerIndex, ref fanSpeedValue);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL_Overdrive5_FanSpeed_Set(int adapterIndex, int thermalControllerIndex, ref AmdDisplayLibraryFanSpeedValue fanSpeedValue) => AmdDisplayLibraryNativeMethods.ADL_Overdrive5_FanSpeed_Set(adapterIndex, thermalControllerIndex, ref fanSpeedValue);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL_Overdrive5_FanSpeedInfo_Get(int adapterIndex, int thermalControllerIndex, ref AmdDisplayLibraryFanSpeedInfo fanSpeedInfo) => AmdDisplayLibraryNativeMethods.ADL_Overdrive5_FanSpeedInfo_Get(adapterIndex, thermalControllerIndex, ref fanSpeedInfo);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL_Overdrive5_FanSpeedToDefault_Set(int adapterIndex, int thermalControllerIndex) => AmdDisplayLibraryNativeMethods.ADL_Overdrive5_FanSpeedToDefault_Set(adapterIndex, thermalControllerIndex);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL_Overdrive6_FanSpeed_Get(int adapterIndex, ref AmdDisplayLibraryOverdrive6FanSpeedValue fanSpeedValue) => AmdDisplayLibraryNativeMethods.ADL_Overdrive6_FanSpeed_Get(adapterIndex, ref fanSpeedValue);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL_Overdrive6_FanSpeed_Reset(int adapterIndex) => AmdDisplayLibraryNativeMethods.ADL_Overdrive6_FanSpeed_Reset(adapterIndex);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL_Overdrive6_FanSpeed_Set(int adapterIndex, ref AmdDisplayLibraryOverdrive6FanSpeedValue fanSpeedValue) => AmdDisplayLibraryNativeMethods.ADL_Overdrive6_FanSpeed_Set(adapterIndex, ref fanSpeedValue);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL_Overdrive6_Temperature_Get(int adapterIndex, ref int temperature) => AmdDisplayLibraryNativeMethods.ADL_Overdrive6_Temperature_Get(adapterIndex, ref temperature);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL2_Adapter_DedicatedVRAMUsage_Get(IntPtr context, int adapterIndex, out int vramUsageInMB) => AmdDisplayLibraryNativeMethods.ADL2_Adapter_DedicatedVRAMUsage_Get(context, adapterIndex, out vramUsageInMB);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL2_Adapter_MemoryInfoX4_Get(IntPtr context, int adapterIndex, out AmdDisplayLibraryMemoryInfo memoryInfo) => AmdDisplayLibraryNativeMethods.ADL2_Adapter_MemoryInfoX4_Get(context, adapterIndex, out memoryInfo);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL2_Adapter_NumberOfAdapters_Get(IntPtr context, ref int numAdapters) => AmdDisplayLibraryNativeMethods.ADL2_Adapter_NumberOfAdapters_Get(context, ref numAdapters);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL2_Adapter_PMLog_Start(IntPtr context, int adapterIndex, ref AmdDisplayLibraryPmLogStartInput startInput, ref AmdDisplayLibraryPmLogStartOutput startOutput, uint device) => AmdDisplayLibraryNativeMethods.ADL2_Adapter_PMLog_Start(context, adapterIndex, ref startInput, ref startOutput, device);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL2_Adapter_PMLog_Stop(IntPtr context, int adapterIndex, uint device) => AmdDisplayLibraryNativeMethods.ADL2_Adapter_PMLog_Stop(context, adapterIndex, device);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL2_Adapter_PMLog_Support_Get(IntPtr context, int adapterIndex, ref AmdDisplayLibraryPmLogSupportInfo supportInfo) => AmdDisplayLibraryNativeMethods.ADL2_Adapter_PMLog_Support_Get(context, adapterIndex, ref supportInfo);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL2_Device_PMLog_Device_Create(IntPtr context, int adapterIndex, ref uint device) => AmdDisplayLibraryNativeMethods.ADL2_Device_PMLog_Device_Create(context, adapterIndex, ref device);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL2_Device_PMLog_Device_Destroy(IntPtr context, uint device) => AmdDisplayLibraryNativeMethods.ADL2_Device_PMLog_Device_Destroy(context, device);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL2_GcnAsicInfo_Get(IntPtr context, int adapterIndex, ref AmdDisplayLibraryGcnInfo gcnInfo) => AmdDisplayLibraryNativeMethods.ADL2_GcnAsicInfo_Get(context, adapterIndex, ref gcnInfo);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL2_Main_Control_Create(AmdDisplayLibraryDelegates.AmdDisplayLibraryMemoryAllocDelegate callback, int connectedAdapters, ref IntPtr context) => AmdDisplayLibraryNativeMethods.ADL2_Main_Control_Create(callback, connectedAdapters, ref context);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL2_Main_Control_Destroy(IntPtr context) => AmdDisplayLibraryNativeMethods.ADL2_Main_Control_Destroy(context);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL2_New_QueryPMLogData_Get(IntPtr context, int adapterIndex, ref AmdDisplayLibraryPmLogDataOutput output) => AmdDisplayLibraryNativeMethods.ADL2_New_QueryPMLogData_Get(context, adapterIndex, ref output);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL2_Overdrive_Caps(IntPtr context, int adapterIndex, ref int supported, ref int enabled, ref int version) => AmdDisplayLibraryNativeMethods.ADL2_Overdrive_Caps(context, adapterIndex, ref supported, ref enabled, ref version);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL2_Overdrive5_CurrentActivity_Get(IntPtr context, int adapterIndex, ref AmdDisplayLibraryActivity activity) => AmdDisplayLibraryNativeMethods.ADL2_Overdrive5_CurrentActivity_Get(context, adapterIndex, ref activity);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL2_Overdrive5_FanSpeed_Get(IntPtr context, int adapterIndex, int thermalControllerIndex, ref AmdDisplayLibraryFanSpeedValue fanSpeedValue) => AmdDisplayLibraryNativeMethods.ADL2_Overdrive5_FanSpeed_Get(context, adapterIndex, thermalControllerIndex, ref fanSpeedValue);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL2_Overdrive5_FanSpeed_Set(IntPtr context, int adapterIndex, int thermalControllerIndex, ref AmdDisplayLibraryFanSpeedValue fanSpeedValue) => AmdDisplayLibraryNativeMethods.ADL2_Overdrive5_FanSpeed_Set(context, adapterIndex, thermalControllerIndex, ref fanSpeedValue);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL2_Overdrive5_FanSpeedInfo_Get(IntPtr context, int adapterIndex, int thermalControllerIndex, ref AmdDisplayLibraryFanSpeedInfo fanSpeedInfo) => AmdDisplayLibraryNativeMethods.ADL2_Overdrive5_FanSpeedInfo_Get(context, adapterIndex, thermalControllerIndex, ref fanSpeedInfo);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL2_Overdrive5_FanSpeedToDefault_Set(IntPtr context, int adapterIndex, int thermalControllerIndex) => AmdDisplayLibraryNativeMethods.ADL2_Overdrive5_FanSpeedToDefault_Set(context, adapterIndex, thermalControllerIndex);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL2_Overdrive5_Temperature_Get(IntPtr context, int adapterIndex, int thermalControllerIndex, ref AmdDisplayLibraryTemperature temperature) => AmdDisplayLibraryNativeMethods.ADL2_Overdrive5_Temperature_Get(context, adapterIndex, thermalControllerIndex, ref temperature);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL2_Overdrive6_CurrentPower_Get(IntPtr context, int adapterIndex, AmdDisplayLibraryPowerType powerType, ref int currentValue) => AmdDisplayLibraryNativeMethods.ADL2_Overdrive6_CurrentPower_Get(context, adapterIndex, powerType, ref currentValue);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL2_OverdriveN_PerformanceStatus_Get(IntPtr context, int adapterIndex, out AmdDisplayLibraryPerformanceStatus performanceStatus) => AmdDisplayLibraryNativeMethods.ADL2_OverdriveN_PerformanceStatus_Get(context, adapterIndex, out performanceStatus);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus ADL2_OverdriveN_Temperature_Get(IntPtr context, int adapterIndex, AmdDisplayLibraryTemperatureType temperatureType, ref int temperature) => AmdDisplayLibraryNativeMethods.ADL2_OverdriveN_Temperature_Get(context, adapterIndex, temperatureType, ref temperature);

        /// <inheritdoc/>
        public override AmdDisplayLibraryStatus GetAdapterInfo(IntPtr context, AmdDisplayLibraryAdapterInfo[] info) => AmdDisplayLibraryNativeMethods.GetAdapterInfo(context, info);
    }
}
