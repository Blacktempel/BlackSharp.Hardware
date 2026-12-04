// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.AMD.Enums;
using BlackSharp.Hardware.GPU.Interop.AMD.Structures;
using System.Runtime.InteropServices;

using static BlackSharp.Hardware.GPU.Interop.AMD.Delegates.AmdDisplayLibraryDelegates;

namespace BlackSharp.Hardware.GPU.Interop.AMD
{
    /// <summary>
    /// Provides native AMD Display Library imports restricted to System32 for 64-bit processes.
    /// </summary>
    internal static class AmdDisplayLibrary64NativeMethods
    {
        #region Fields

        /// <summary>
        /// Identifies the architecture-specific AMD Display Library installed in the Windows system directory.
        /// </summary>
        const string LibraryName = "atiadlxx.dll";

        #endregion

        #region Imports

        /// <summary>
        /// Initializes the process-wide AMD Display Library context.
        /// </summary>
        /// <param name="callback">The allocator for native results.</param>
        /// <param name="connectedAdapters">Whether to enumerate only connected adapters.</param>
        /// <returns>The AMD Display Library status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL_Main_Control_Create(AmdDisplayLibraryMemoryAllocDelegate callback, int connectedAdapters);

        /// <summary>
        /// Releases the process-wide AMD Display Library context.
        /// </summary>
        /// <returns>The AMD Display Library status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL_Main_Control_Destroy();

        /// <summary>
        /// Reads the adapter count from the process-wide context.
        /// </summary>
        /// <param name="adapterCount">Receives the number of adapters.</param>
        /// <returns>The AMD Display Library status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL_Adapter_NumberOfAdapters_Get(ref int adapterCount);

        /// <summary>
        /// Reads adapter information into a caller-provided buffer.
        /// </summary>
        /// <param name="adapterInfo">Receives the native adapter structures.</param>
        /// <param name="size">The destination buffer size in bytes.</param>
        /// <returns>The AMD Display Library status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL_Adapter_AdapterInfo_Get(IntPtr adapterInfo, int size);

        /// <summary>
        /// Reads the adapter's Overdrive 5 clocks and activity.
        /// </summary>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="activity">Supplies its size and receives the native clock and activity values.</param>
        /// <returns>The AMD Display Library status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL_Overdrive5_CurrentActivity_Get(int adapterIndex, ref AmdDisplayLibraryActivity activity);

        /// <summary>
        /// Reads the Overdrive 5 thermal controller temperature.
        /// </summary>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="thermalControllerIndex">The thermal controller index within the adapter.</param>
        /// <param name="temperature">Supplies its size and receives the temperature in millidegrees Celsius.</param>
        /// <returns>The AMD Display Library status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL_Overdrive5_Temperature_Get(int adapterIndex, int thermalControllerIndex, ref AmdDisplayLibraryTemperature temperature);

        /// <summary>
        /// Reads the selected thermal controller's Overdrive 5 fan speed.
        /// </summary>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="thermalControllerIndex">The thermal controller index within the adapter.</param>
        /// <param name="fanSpeedValue">Specifies or receives the requested fan-speed value and units.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL_Overdrive5_FanSpeed_Get(
            int adapterIndex,
            int thermalControllerIndex,
            ref AmdDisplayLibraryFanSpeedValue fanSpeedValue);

        /// <summary>
        /// Sets the selected thermal controller's Overdrive 5 fan speed.
        /// </summary>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="thermalControllerIndex">The thermal controller index within the adapter.</param>
        /// <param name="fanSpeedValue">Specifies or receives the requested fan-speed value and units.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL_Overdrive5_FanSpeed_Set(
            int adapterIndex,
            int thermalControllerIndex,
            ref AmdDisplayLibraryFanSpeedValue fanSpeedValue);

        /// <summary>
        /// Reads the fan-speed ranges supported by the selected thermal controller.
        /// </summary>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="thermalControllerIndex">The thermal controller index within the adapter.</param>
        /// <param name="fanSpeedInfo">Receives the supported fan-speed limits and units.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL_Overdrive5_FanSpeedInfo_Get(
            int adapterIndex,
            int thermalControllerIndex,
            ref AmdDisplayLibraryFanSpeedInfo fanSpeedInfo);

        /// <summary>
        /// Restores the selected thermal controller's default fan-speed policy.
        /// </summary>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="thermalControllerIndex">The thermal controller index within the adapter.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL_Overdrive5_FanSpeedToDefault_Set(
            int adapterIndex,
            int thermalControllerIndex);

        /// <summary>
        /// Reads the adapter's Overdrive 6 fan-speed state.
        /// </summary>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="fanSpeedValue">Specifies or receives the requested fan-speed value and units.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL_Overdrive6_FanSpeed_Get(
            int adapterIndex,
            ref AmdDisplayLibraryOverdrive6FanSpeedValue fanSpeedValue);

        /// <summary>
        /// Restores the adapter's default Overdrive 6 fan-speed policy.
        /// </summary>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL_Overdrive6_FanSpeed_Reset(int adapterIndex);

        /// <summary>
        /// Sets the adapter's Overdrive 6 fan-speed state.
        /// </summary>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="fanSpeedValue">Specifies or receives the requested fan-speed value and units.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL_Overdrive6_FanSpeed_Set(
            int adapterIndex,
            ref AmdDisplayLibraryOverdrive6FanSpeedValue fanSpeedValue);

        /// <summary>
        /// Reads the adapter's Overdrive 6 temperature.
        /// </summary>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="temperature">Specifies or receives the native temperature value.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL_Overdrive6_Temperature_Get(int adapterIndex, ref int temperature);

        /// <summary>
        /// Queries whether an adapter is currently active.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="status">Receives whether the adapter is active.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_Adapter_Active_Get(
            IntPtr context,
            int adapterIndex,
            out int status);

        /// <summary>
        /// Reads the adapter's dedicated video-memory usage.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="vramUsageInMB">Receives the dedicated video-memory usage in megabytes.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_Adapter_DedicatedVRAMUsage_Get(
            IntPtr context,
            int adapterIndex,
            out int vramUsageInMB);

        /// <summary>
        /// Reads the adapter's extended video-memory information.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="memoryInfo">Receives the extended video-memory information.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_Adapter_MemoryInfoX4_Get(
            IntPtr context,
            int adapterIndex,
            out AmdDisplayLibraryMemoryInfo memoryInfo);

        /// <summary>
        /// Queries the number of adapters exposed by the ADL context.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="numAdapters">Receives the number of adapters.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_Adapter_NumberOfAdapters_Get(IntPtr context, ref int numAdapters);

        /// <summary>
        /// Starts power-management logging for the selected adapter and logging device.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="startInput">Specifies the requested power-management logging configuration.</param>
        /// <param name="startOutput">Receives the power-management logging output handles and state.</param>
        /// <param name="device">The power-management logging device handle.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_Adapter_PMLog_Start(
            IntPtr context,
            int adapterIndex,
            ref AmdDisplayLibraryPmLogStartInput startInput,
            ref AmdDisplayLibraryPmLogStartOutput startOutput,
            uint device);

        /// <summary>
        /// Stops power-management logging for the selected adapter and logging device.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="device">The power-management logging device handle.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_Adapter_PMLog_Stop(IntPtr context, int adapterIndex, uint device);

        /// <summary>
        /// Queries the power-management log sensors supported by an adapter.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="supportInfo">Receives the supported power-management log sensors.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_Adapter_PMLog_Support_Get(
            IntPtr context,
            int adapterIndex,
            ref AmdDisplayLibraryPmLogSupportInfo supportInfo);

        /// <summary>
        /// Creates a power-management logging device for the selected adapter.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="device">The power-management logging device handle.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_Device_PMLog_Device_Create(
            IntPtr context,
            int adapterIndex,
            ref uint device);

        /// <summary>
        /// Destroys a previously created power-management logging device.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="device">The power-management logging device handle.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_Device_PMLog_Device_Destroy(IntPtr context, uint device);

        /// <summary>
        /// Reads the selected adapter's GCN ASIC information.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="gcnInfo">Receives the GCN ASIC information.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_GcnAsicInfo_Get(
            IntPtr context,
            int adapterIndex,
            ref AmdDisplayLibraryGcnInfo gcnInfo);

        /// <summary>
        /// Creates an ADL control context with the supplied native memory allocator.
        /// </summary>
        /// <param name="callback">The allocator called by ADL when it needs native memory.</param>
        /// <param name="connectedAdapters">Whether to enumerate only adapters connected to a display.</param>
        /// <param name="context">The ADL control context.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_Main_Control_Create(
            AmdDisplayLibraryMemoryAllocDelegate callback,
            int connectedAdapters,
            ref IntPtr context);

        /// <summary>
        /// Destroys a previously created ADL control context.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_Main_Control_Destroy(IntPtr context);

        /// <summary>
        /// Reads the adapter's latest power-management log sample.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="output">Receives the latest power-management log sample.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_New_QueryPMLogData_Get(
            IntPtr context,
            int adapterIndex,
            ref AmdDisplayLibraryPmLogDataOutput output);

        /// <summary>
        /// Queries the adapter's supported and enabled Overdrive version.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="supported">Receives whether Overdrive is supported.</param>
        /// <param name="enabled">Receives whether Overdrive is enabled.</param>
        /// <param name="version">Receives the supported Overdrive version.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_Overdrive_Caps(
            IntPtr context,
            int adapterIndex,
            ref int supported,
            ref int enabled,
            ref int version);

        /// <summary>
        /// Reads the adapter's current Overdrive 5 activity sample.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="activity">Receives the current activity and clock measurements.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_Overdrive5_CurrentActivity_Get(
            IntPtr context,
            int adapterIndex,
            ref AmdDisplayLibraryActivity activity);

        /// <summary>
        /// Reads the selected thermal controller's Overdrive 5 fan speed.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="thermalControllerIndex">The thermal controller index within the adapter.</param>
        /// <param name="fanSpeedValue">Specifies or receives the requested fan-speed value and units.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_Overdrive5_FanSpeed_Get(
            IntPtr context,
            int adapterIndex,
            int thermalControllerIndex,
            ref AmdDisplayLibraryFanSpeedValue fanSpeedValue);

        /// <summary>
        /// Sets the selected thermal controller's Overdrive 5 fan speed.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="thermalControllerIndex">The thermal controller index within the adapter.</param>
        /// <param name="fanSpeedValue">Specifies or receives the requested fan-speed value and units.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_Overdrive5_FanSpeed_Set(
            IntPtr context,
            int adapterIndex,
            int thermalControllerIndex,
            ref AmdDisplayLibraryFanSpeedValue fanSpeedValue);

        /// <summary>
        /// Reads the selected thermal controller's supported fan-speed ranges.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="thermalControllerIndex">The thermal controller index within the adapter.</param>
        /// <param name="fanSpeedInfo">Receives the supported fan-speed limits and units.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_Overdrive5_FanSpeedInfo_Get(
            IntPtr context,
            int adapterIndex,
            int thermalControllerIndex,
            ref AmdDisplayLibraryFanSpeedInfo fanSpeedInfo);

        /// <summary>
        /// Restores the selected thermal controller's default fan-speed policy.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="thermalControllerIndex">The thermal controller index within the adapter.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_Overdrive5_FanSpeedToDefault_Set(
            IntPtr context,
            int adapterIndex,
            int thermalControllerIndex);

        /// <summary>
        /// Reads the selected thermal controller's Overdrive 5 temperature.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="thermalControllerIndex">The thermal controller index within the adapter.</param>
        /// <param name="temperature">Specifies or receives the native temperature value.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_Overdrive5_Temperature_Get(
            IntPtr context,
            int adapterIndex,
            int thermalControllerIndex,
            ref AmdDisplayLibraryTemperature temperature);

        /// <summary>
        /// Reads the selected Overdrive 6 power measurement.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="powerType">Selects the Overdrive power measurement.</param>
        /// <param name="currentValue">Receives the selected native power measurement.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_Overdrive6_CurrentPower_Get(
            IntPtr context,
            int adapterIndex,
            AmdDisplayLibraryPowerType powerType,
            ref int currentValue);

        /// <summary>
        /// Reads the adapter's current Overdrive 8 settings.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="currentSetting">Points to the caller-allocated current-settings buffer.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_Overdrive8_Current_Setting_Get(
            IntPtr context,
            int adapterIndex,
            IntPtr currentSetting);

        /// <summary>
        /// Reads the adapter's initial Overdrive 8 settings and capabilities.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="initSetting">Points to the caller-allocated initial-settings buffer.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_Overdrive8_Init_Setting_Get(
            IntPtr context,
            int adapterIndex,
            IntPtr initSetting);

        /// <summary>
        /// Reads the adapter's Overdrive N tuning capabilities.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="capabilities">Points to the caller-allocated tuning-capabilities buffer.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_OverdriveN_Capabilities_Get(
            IntPtr context,
            int adapterIndex,
            IntPtr capabilities);

        /// <summary>
        /// Reads the adapter's extended Overdrive N tuning capabilities.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="capabilities">Points to the caller-allocated tuning-capabilities buffer.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_OverdriveN_CapabilitiesX2_Get(
            IntPtr context,
            int adapterIndex,
            IntPtr capabilities);

        /// <summary>
        /// Reads the adapter's Overdrive N memory-clock levels.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="performanceLevels">Points to the caller-allocated clock-level buffer.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_OverdriveN_MemoryClocks_Get(
            IntPtr context,
            int adapterIndex,
            IntPtr performanceLevels);

        /// <summary>
        /// Reads the adapter's extended Overdrive N memory-clock levels.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="performanceLevels">Points to the caller-allocated clock-level buffer.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_OverdriveN_MemoryClocksX2_Get(
            IntPtr context,
            int adapterIndex,
            IntPtr performanceLevels);

        /// <summary>
        /// Reads the adapter's current Overdrive N performance state.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="performanceStatus">Receives the current performance state.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_OverdriveN_PerformanceStatus_Get(
            IntPtr context,
            int adapterIndex,
            out AmdDisplayLibraryPerformanceStatus performanceStatus);

        /// <summary>
        /// Reads the adapter's Overdrive N system-clock levels.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="performanceLevels">Points to the caller-allocated clock-level buffer.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_OverdriveN_SystemClocks_Get(
            IntPtr context,
            int adapterIndex,
            IntPtr performanceLevels);

        /// <summary>
        /// Reads the adapter's extended Overdrive N system-clock levels.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="performanceLevels">Points to the caller-allocated clock-level buffer.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_OverdriveN_SystemClocksX2_Get(
            IntPtr context,
            int adapterIndex,
            IntPtr performanceLevels);

        /// <summary>
        /// Reads the selected Overdrive N temperature sensor.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="temperatureType">Selects the temperature sensor.</param>
        /// <param name="temperature">Specifies or receives the native temperature value.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_OverdriveN_Temperature_Get(
            IntPtr context,
            int adapterIndex,
            AmdDisplayLibraryTemperatureType temperatureType,
            ref int temperature);

        /// <summary>
        /// Reads adapter information into a caller-allocated native buffer.
        /// </summary>
        /// <param name="context">The ADL control context.</param>
        /// <param name="adapterInfo">Points to the caller-allocated adapter-information buffer.</param>
        /// <param name="size">The size of the caller-allocated native buffer in bytes.</param>
        /// <returns>The status reported by the AMD Display Library.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern AmdDisplayLibraryStatus ADL2_Adapter_AdapterInfo_Get(IntPtr context, IntPtr adapterInfo, int size);

        #endregion
    }
}
