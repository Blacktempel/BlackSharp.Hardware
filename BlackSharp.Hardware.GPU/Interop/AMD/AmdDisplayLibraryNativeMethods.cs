// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.AMD.Enums;
using BlackSharp.Hardware.GPU.Interop.AMD.Structures;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

using static BlackSharp.Hardware.GPU.Interop.AMD.Delegates.AmdDisplayLibraryDelegates;

namespace BlackSharp.Hardware.GPU.Interop.AMD
{
    /// <summary>
    /// Provides the AMD display library native methods implementation used by the hardware monitoring system.
    /// </summary>
    [ExcludeFromCodeCoverage]
    internal static class AmdDisplayLibraryNativeMethods
    {
        #region Fields

        /// <summary>
        /// Carries the fan speed type percent value exchanged with the native API.
        /// </summary>
        public const int FanSpeedTypePercent            = 1;

        /// <summary>
        /// Carries the fan speed type RPM value exchanged with the native API.
        /// </summary>
        public const int FanSpeedTypeRpm                = 2;

        /// <summary>
        /// Carries the fan control flag user defined speed value exchanged with the native API.
        /// </summary>
        public const int FanControlFlagUserDefinedSpeed = 1;

        /// <summary>
        /// Carries the fan control supports percent read value exchanged with the native API.
        /// </summary>
        public const int FanControlSupportsPercentRead  = 1;

        /// <summary>
        /// Carries the fan control supports percent write value exchanged with the native API.
        /// </summary>
        public const int FanControlSupportsPercentWrite = 2;

        /// <summary>
        /// Carries the max adapters value exchanged with the native API.
        /// </summary>
        public const int MaxAdapters                    = 40;

        /// <summary>
        /// Carries the max path value exchanged with the native API.
        /// </summary>
        public const int MaxPath                        = 256;

        /// <summary>
        /// Carries the max pm log sensors value exchanged with the native API.
        /// </summary>
        public const int MaxPmLogSensors                = 256;

        /// <summary>
        /// Carries the vendor ID value exchanged with the native API.
        /// </summary>
        public const int VendorID                       = 0x1002;

        /// <summary>
        /// Represents AMD's PCI vendor ID as returned in decimal notation by legacy ADL.
        /// </summary>
        private const int LegacyAMDVendorID             = 1002;

        /// <summary>
        /// Carries the memory alloc value exchanged with the native API.
        /// </summary>
        public static readonly AmdDisplayLibraryMemoryAllocDelegate MemoryAlloc = Marshal.AllocHGlobal;

        #endregion

        #region Public

        /// <summary>
        /// Retrieves adapter info.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="info">The info used by the operation.</param>
        /// <returns>The requested adapter info.</returns>
        public static AmdDisplayLibraryStatus GetAdapterInfo(IntPtr context, AmdDisplayLibraryAdapterInfo[] info)
        {
            var elementSize = Marshal.SizeOf<AmdDisplayLibraryAdapterInfo>();
            int size        = info.Length * elementSize;
            var buffer      = Marshal.AllocHGlobal(size);

            try
            {
                var status = context == IntPtr.Zero
                    ? ADL_Adapter_AdapterInfo_Get(buffer, size)
                    : ADL2_Adapter_AdapterInfo_Get(context, buffer, size);

                if (status != AmdDisplayLibraryStatus.Ok)
                {
                    return status;
                }

                // Convert native descriptors and normalize ADL's vendor identifiers.
                for (int i = 0; i < info.Length; ++i)
                {
                    info[i] = Marshal.PtrToStructure<AmdDisplayLibraryAdapterInfo>(IntPtr.Add(buffer, i * elementSize));
                    info[i].VendorID = ResolveVendorID(info[i]);
                }

                return status;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        /// <summary>
        /// Determines whether ok.
        /// </summary>
        /// <param name="status">The status used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsOk(AmdDisplayLibraryStatus status)
        {
            return status == AmdDisplayLibraryStatus.Ok;
        }

        /// <summary>
        /// Processes uses pm log for the AMD display library native methods component.
        /// </summary>
        /// <param name="familyID">The family ID used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool UsesPmLog(int familyID)
        {
            return familyID >= 141;
        }

        /// <summary>
        /// Initializes the process-wide AMD Display Library context.
        /// </summary>
        /// <param name="callback">The allocator for native results.</param>
        /// <param name="connectedAdapters">Whether to enumerate only connected adapters.</param>
        /// <returns>The AMD Display Library status.</returns>
        public static AmdDisplayLibraryStatus ADL_Main_Control_Create(AmdDisplayLibraryMemoryAllocDelegate callback, int connectedAdapters)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL_Main_Control_Create(callback, connectedAdapters)
                : AmdDisplayLibrary32NativeMethods.ADL_Main_Control_Create(callback, connectedAdapters);
        }

        /// <summary>
        /// Releases the process-wide AMD Display Library context.
        /// </summary>
        /// <returns>The AMD Display Library status.</returns>
        public static AmdDisplayLibraryStatus ADL_Main_Control_Destroy()
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL_Main_Control_Destroy()
                : AmdDisplayLibrary32NativeMethods.ADL_Main_Control_Destroy();
        }

        /// <summary>
        /// Reads the adapter count from the process-wide context.
        /// </summary>
        /// <param name="adapterCount">Receives the number of adapters.</param>
        /// <returns>The AMD Display Library status.</returns>
        public static AmdDisplayLibraryStatus ADL_Adapter_NumberOfAdapters_Get(ref int adapterCount)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL_Adapter_NumberOfAdapters_Get(ref adapterCount)
                : AmdDisplayLibrary32NativeMethods.ADL_Adapter_NumberOfAdapters_Get(ref adapterCount);
        }

        /// <summary>
        /// Reads the adapter's Overdrive 5 clocks and activity.
        /// </summary>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="activity">Supplies its size and receives the native clock and activity values.</param>
        /// <returns>The AMD Display Library status.</returns>
        public static AmdDisplayLibraryStatus ADL_Overdrive5_CurrentActivity_Get(int adapterIndex, ref AmdDisplayLibraryActivity activity)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL_Overdrive5_CurrentActivity_Get(adapterIndex, ref activity)
                : AmdDisplayLibrary32NativeMethods.ADL_Overdrive5_CurrentActivity_Get(adapterIndex, ref activity);
        }

        /// <summary>
        /// Reads the Overdrive 5 thermal controller temperature.
        /// </summary>
        /// <param name="adapterIndex">The native adapter index.</param>
        /// <param name="thermalControllerIndex">The thermal controller index within the adapter.</param>
        /// <param name="temperature">Supplies its size and receives the temperature in millidegrees Celsius.</param>
        /// <returns>The AMD Display Library status.</returns>
        public static AmdDisplayLibraryStatus ADL_Overdrive5_Temperature_Get(int adapterIndex, int thermalControllerIndex, ref AmdDisplayLibraryTemperature temperature)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL_Overdrive5_Temperature_Get(adapterIndex, thermalControllerIndex, ref temperature)
                : AmdDisplayLibrary32NativeMethods.ADL_Overdrive5_Temperature_Get(adapterIndex, thermalControllerIndex, ref temperature);
        }

        /// <summary>
        /// Invokes the native <c>ADL_Overdrive5_FanSpeed_Get</c> function.
        /// </summary>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="thermalControllerIndex">The thermal controller index used by the operation.</param>
        /// <param name="fanSpeedValue">The fan speed value used by the operation.</param>
        /// <returns>The value produced by ADL Overdrive5 fan speed get.</returns>
        public static AmdDisplayLibraryStatus ADL_Overdrive5_FanSpeed_Get(
            int adapterIndex,
            int thermalControllerIndex,
            ref AmdDisplayLibraryFanSpeedValue fanSpeedValue)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL_Overdrive5_FanSpeed_Get(adapterIndex, thermalControllerIndex, ref fanSpeedValue)
                : AmdDisplayLibrary32NativeMethods.ADL_Overdrive5_FanSpeed_Get(adapterIndex, thermalControllerIndex, ref fanSpeedValue);
        }

        /// <summary>
        /// Invokes the native <c>ADL_Overdrive5_FanSpeed_Set</c> function.
        /// </summary>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="thermalControllerIndex">The thermal controller index used by the operation.</param>
        /// <param name="fanSpeedValue">The fan speed value used by the operation.</param>
        /// <returns>The value produced by ADL Overdrive5 fan speed set.</returns>
        public static AmdDisplayLibraryStatus ADL_Overdrive5_FanSpeed_Set(
            int adapterIndex,
            int thermalControllerIndex,
            ref AmdDisplayLibraryFanSpeedValue fanSpeedValue)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL_Overdrive5_FanSpeed_Set(adapterIndex, thermalControllerIndex, ref fanSpeedValue)
                : AmdDisplayLibrary32NativeMethods.ADL_Overdrive5_FanSpeed_Set(adapterIndex, thermalControllerIndex, ref fanSpeedValue);
        }

        /// <summary>
        /// Invokes the native <c>ADL_Overdrive5_FanSpeedInfo_Get</c> function.
        /// </summary>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="thermalControllerIndex">The thermal controller index used by the operation.</param>
        /// <param name="fanSpeedInfo">The fan speed info used by the operation.</param>
        /// <returns>The value produced by ADL Overdrive5 fan speed info get.</returns>
        public static AmdDisplayLibraryStatus ADL_Overdrive5_FanSpeedInfo_Get(
            int adapterIndex,
            int thermalControllerIndex,
            ref AmdDisplayLibraryFanSpeedInfo fanSpeedInfo)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL_Overdrive5_FanSpeedInfo_Get(adapterIndex, thermalControllerIndex, ref fanSpeedInfo)
                : AmdDisplayLibrary32NativeMethods.ADL_Overdrive5_FanSpeedInfo_Get(adapterIndex, thermalControllerIndex, ref fanSpeedInfo);
        }

        /// <summary>
        /// Invokes the native <c>ADL_Overdrive5_FanSpeedToDefault_Set</c> function.
        /// </summary>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="thermalControllerIndex">The thermal controller index used by the operation.</param>
        /// <returns>The value produced by ADL Overdrive5 fan speed to default set.</returns>
        public static AmdDisplayLibraryStatus ADL_Overdrive5_FanSpeedToDefault_Set(
            int adapterIndex,
            int thermalControllerIndex)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL_Overdrive5_FanSpeedToDefault_Set(adapterIndex, thermalControllerIndex)
                : AmdDisplayLibrary32NativeMethods.ADL_Overdrive5_FanSpeedToDefault_Set(adapterIndex, thermalControllerIndex);
        }

        /// <summary>
        /// Invokes the native <c>ADL_Overdrive6_FanSpeed_Get</c> function.
        /// </summary>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="fanSpeedValue">The fan speed value used by the operation.</param>
        /// <returns>The value produced by ADL Overdrive6 fan speed get.</returns>
        public static AmdDisplayLibraryStatus ADL_Overdrive6_FanSpeed_Get(
            int adapterIndex,
            ref AmdDisplayLibraryOverdrive6FanSpeedValue fanSpeedValue)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL_Overdrive6_FanSpeed_Get(adapterIndex, ref fanSpeedValue)
                : AmdDisplayLibrary32NativeMethods.ADL_Overdrive6_FanSpeed_Get(adapterIndex, ref fanSpeedValue);
        }

        /// <summary>
        /// Invokes the native <c>ADL_Overdrive6_FanSpeed_Reset</c> function.
        /// </summary>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <returns>The value produced by ADL Overdrive6 fan speed reset.</returns>
        public static AmdDisplayLibraryStatus ADL_Overdrive6_FanSpeed_Reset(int adapterIndex)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL_Overdrive6_FanSpeed_Reset(adapterIndex)
                : AmdDisplayLibrary32NativeMethods.ADL_Overdrive6_FanSpeed_Reset(adapterIndex);
        }

        /// <summary>
        /// Invokes the native <c>ADL_Overdrive6_FanSpeed_Set</c> function.
        /// </summary>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="fanSpeedValue">The fan speed value used by the operation.</param>
        /// <returns>The value produced by ADL Overdrive6 fan speed set.</returns>
        public static AmdDisplayLibraryStatus ADL_Overdrive6_FanSpeed_Set(
            int adapterIndex,
            ref AmdDisplayLibraryOverdrive6FanSpeedValue fanSpeedValue)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL_Overdrive6_FanSpeed_Set(adapterIndex, ref fanSpeedValue)
                : AmdDisplayLibrary32NativeMethods.ADL_Overdrive6_FanSpeed_Set(adapterIndex, ref fanSpeedValue);
        }

        /// <summary>
        /// Invokes the native <c>ADL_Overdrive6_Temperature_Get</c> function.
        /// </summary>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="temperature">The temperature used by the operation.</param>
        /// <returns>The value produced by ADL Overdrive6 temperature get.</returns>
        public static AmdDisplayLibraryStatus ADL_Overdrive6_Temperature_Get(int adapterIndex, ref int temperature)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL_Overdrive6_Temperature_Get(adapterIndex, ref temperature)
                : AmdDisplayLibrary32NativeMethods.ADL_Overdrive6_Temperature_Get(adapterIndex, ref temperature);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_Adapter_Active_Get</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="status">When this method returns, contains the status result.</param>
        /// <returns>The value produced by ADL2 adapter active get.</returns>
        public static AmdDisplayLibraryStatus ADL2_Adapter_Active_Get(
            IntPtr context,
            int adapterIndex,
            out int status)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_Adapter_Active_Get(context, adapterIndex, out status)
                : AmdDisplayLibrary32NativeMethods.ADL2_Adapter_Active_Get(context, adapterIndex, out status);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_Adapter_DedicatedVRAMUsage_Get</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="vramUsageInMB">When this method returns, contains the VRAM usage in MB result.</param>
        /// <returns>The value produced by ADL2 adapter dedicated VRAM usage get.</returns>
        public static AmdDisplayLibraryStatus ADL2_Adapter_DedicatedVRAMUsage_Get(
            IntPtr context,
            int adapterIndex,
            out int vramUsageInMB)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_Adapter_DedicatedVRAMUsage_Get(context, adapterIndex, out vramUsageInMB)
                : AmdDisplayLibrary32NativeMethods.ADL2_Adapter_DedicatedVRAMUsage_Get(context, adapterIndex, out vramUsageInMB);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_Adapter_MemoryInfoX4_Get</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="memoryInfo">When this method returns, contains the memory info result.</param>
        /// <returns>The value produced by ADL2 adapter memory info X 4 get.</returns>
        public static AmdDisplayLibraryStatus ADL2_Adapter_MemoryInfoX4_Get(
            IntPtr context,
            int adapterIndex,
            out AmdDisplayLibraryMemoryInfo memoryInfo)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_Adapter_MemoryInfoX4_Get(context, adapterIndex, out memoryInfo)
                : AmdDisplayLibrary32NativeMethods.ADL2_Adapter_MemoryInfoX4_Get(context, adapterIndex, out memoryInfo);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_Adapter_NumberOfAdapters_Get</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="numAdapters">The num adapters used by the operation.</param>
        /// <returns>The value produced by ADL2 adapter number of adapters get.</returns>
        public static AmdDisplayLibraryStatus ADL2_Adapter_NumberOfAdapters_Get(IntPtr context, ref int numAdapters)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_Adapter_NumberOfAdapters_Get(context, ref numAdapters)
                : AmdDisplayLibrary32NativeMethods.ADL2_Adapter_NumberOfAdapters_Get(context, ref numAdapters);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_Adapter_PMLog_Start</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="startInput">The start input used by the operation.</param>
        /// <param name="startOutput">The start output used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The value produced by ADL2 adapter PM log start.</returns>
        public static AmdDisplayLibraryStatus ADL2_Adapter_PMLog_Start(
            IntPtr context,
            int adapterIndex,
            ref AmdDisplayLibraryPmLogStartInput startInput,
            ref AmdDisplayLibraryPmLogStartOutput startOutput,
            uint device)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_Adapter_PMLog_Start(context, adapterIndex, ref startInput, ref startOutput, device)
                : AmdDisplayLibrary32NativeMethods.ADL2_Adapter_PMLog_Start(context, adapterIndex, ref startInput, ref startOutput, device);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_Adapter_PMLog_Stop</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The value produced by ADL2 adapter PM log stop.</returns>
        public static AmdDisplayLibraryStatus ADL2_Adapter_PMLog_Stop(IntPtr context, int adapterIndex, uint device)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_Adapter_PMLog_Stop(context, adapterIndex, device)
                : AmdDisplayLibrary32NativeMethods.ADL2_Adapter_PMLog_Stop(context, adapterIndex, device);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_Adapter_PMLog_Support_Get</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="supportInfo">The support info used by the operation.</param>
        /// <returns>The value produced by ADL2 adapter PM log support get.</returns>
        public static AmdDisplayLibraryStatus ADL2_Adapter_PMLog_Support_Get(
            IntPtr context,
            int adapterIndex,
            ref AmdDisplayLibraryPmLogSupportInfo supportInfo)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_Adapter_PMLog_Support_Get(context, adapterIndex, ref supportInfo)
                : AmdDisplayLibrary32NativeMethods.ADL2_Adapter_PMLog_Support_Get(context, adapterIndex, ref supportInfo);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_Device_PMLog_Device_Create</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The value produced by ADL2 device PM log device create.</returns>
        public static AmdDisplayLibraryStatus ADL2_Device_PMLog_Device_Create(
            IntPtr context,
            int adapterIndex,
            ref uint device)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_Device_PMLog_Device_Create(context, adapterIndex, ref device)
                : AmdDisplayLibrary32NativeMethods.ADL2_Device_PMLog_Device_Create(context, adapterIndex, ref device);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_Device_PMLog_Device_Destroy</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The value produced by ADL2 device PM log device destroy.</returns>
        public static AmdDisplayLibraryStatus ADL2_Device_PMLog_Device_Destroy(IntPtr context, uint device)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_Device_PMLog_Device_Destroy(context, device)
                : AmdDisplayLibrary32NativeMethods.ADL2_Device_PMLog_Device_Destroy(context, device);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_GcnAsicInfo_Get</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="gcnInfo">The gcn info used by the operation.</param>
        /// <returns>The value produced by ADL2 gcn asic info get.</returns>
        public static AmdDisplayLibraryStatus ADL2_GcnAsicInfo_Get(
            IntPtr context,
            int adapterIndex,
            ref AmdDisplayLibraryGcnInfo gcnInfo)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_GcnAsicInfo_Get(context, adapterIndex, ref gcnInfo)
                : AmdDisplayLibrary32NativeMethods.ADL2_GcnAsicInfo_Get(context, adapterIndex, ref gcnInfo);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_Main_Control_Create</c> function.
        /// </summary>
        /// <param name="callback">The callback used by the operation.</param>
        /// <param name="connectedAdapters">The connected adapters used by the operation.</param>
        /// <param name="context">The context used by the operation.</param>
        /// <returns>The value produced by ADL2 main control create.</returns>
        public static AmdDisplayLibraryStatus ADL2_Main_Control_Create(
            AmdDisplayLibraryMemoryAllocDelegate callback,
            int connectedAdapters,
            ref IntPtr context)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_Main_Control_Create(callback, connectedAdapters, ref context)
                : AmdDisplayLibrary32NativeMethods.ADL2_Main_Control_Create(callback, connectedAdapters, ref context);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_Main_Control_Destroy</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <returns>The value produced by ADL2 main control destroy.</returns>
        public static AmdDisplayLibraryStatus ADL2_Main_Control_Destroy(IntPtr context)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_Main_Control_Destroy(context)
                : AmdDisplayLibrary32NativeMethods.ADL2_Main_Control_Destroy(context);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_New_QueryPMLogData_Get</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="output">The output used by the operation.</param>
        /// <returns>The value produced by ADL2 new query PM log data get.</returns>
        public static AmdDisplayLibraryStatus ADL2_New_QueryPMLogData_Get(
            IntPtr context,
            int adapterIndex,
            ref AmdDisplayLibraryPmLogDataOutput output)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_New_QueryPMLogData_Get(context, adapterIndex, ref output)
                : AmdDisplayLibrary32NativeMethods.ADL2_New_QueryPMLogData_Get(context, adapterIndex, ref output);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_Overdrive_Caps</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="supported">The supported used by the operation.</param>
        /// <param name="enabled">The enabled used by the operation.</param>
        /// <param name="version">The version used by the operation.</param>
        /// <returns>The value produced by ADL2 overdrive caps.</returns>
        public static AmdDisplayLibraryStatus ADL2_Overdrive_Caps(
            IntPtr context,
            int adapterIndex,
            ref int supported,
            ref int enabled,
            ref int version)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_Overdrive_Caps(context, adapterIndex, ref supported, ref enabled, ref version)
                : AmdDisplayLibrary32NativeMethods.ADL2_Overdrive_Caps(context, adapterIndex, ref supported, ref enabled, ref version);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_Overdrive5_CurrentActivity_Get</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="activity">The activity used by the operation.</param>
        /// <returns>The value produced by ADL2 Overdrive5 current activity get.</returns>
        public static AmdDisplayLibraryStatus ADL2_Overdrive5_CurrentActivity_Get(
            IntPtr context,
            int adapterIndex,
            ref AmdDisplayLibraryActivity activity)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_Overdrive5_CurrentActivity_Get(context, adapterIndex, ref activity)
                : AmdDisplayLibrary32NativeMethods.ADL2_Overdrive5_CurrentActivity_Get(context, adapterIndex, ref activity);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_Overdrive5_FanSpeed_Get</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="thermalControllerIndex">The thermal controller index used by the operation.</param>
        /// <param name="fanSpeedValue">The fan speed value used by the operation.</param>
        /// <returns>The value produced by ADL2 Overdrive5 fan speed get.</returns>
        public static AmdDisplayLibraryStatus ADL2_Overdrive5_FanSpeed_Get(
            IntPtr context,
            int adapterIndex,
            int thermalControllerIndex,
            ref AmdDisplayLibraryFanSpeedValue fanSpeedValue)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_Overdrive5_FanSpeed_Get(context, adapterIndex, thermalControllerIndex, ref fanSpeedValue)
                : AmdDisplayLibrary32NativeMethods.ADL2_Overdrive5_FanSpeed_Get(context, adapterIndex, thermalControllerIndex, ref fanSpeedValue);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_Overdrive5_FanSpeed_Set</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="thermalControllerIndex">The thermal controller index used by the operation.</param>
        /// <param name="fanSpeedValue">The fan speed value used by the operation.</param>
        /// <returns>The value produced by ADL2 Overdrive5 fan speed set.</returns>
        public static AmdDisplayLibraryStatus ADL2_Overdrive5_FanSpeed_Set(
            IntPtr context,
            int adapterIndex,
            int thermalControllerIndex,
            ref AmdDisplayLibraryFanSpeedValue fanSpeedValue)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_Overdrive5_FanSpeed_Set(context, adapterIndex, thermalControllerIndex, ref fanSpeedValue)
                : AmdDisplayLibrary32NativeMethods.ADL2_Overdrive5_FanSpeed_Set(context, adapterIndex, thermalControllerIndex, ref fanSpeedValue);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_Overdrive5_FanSpeedInfo_Get</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="thermalControllerIndex">The thermal controller index used by the operation.</param>
        /// <param name="fanSpeedInfo">The fan speed info used by the operation.</param>
        /// <returns>The value produced by ADL2 Overdrive5 fan speed info get.</returns>
        public static AmdDisplayLibraryStatus ADL2_Overdrive5_FanSpeedInfo_Get(
            IntPtr context,
            int adapterIndex,
            int thermalControllerIndex,
            ref AmdDisplayLibraryFanSpeedInfo fanSpeedInfo)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_Overdrive5_FanSpeedInfo_Get(context, adapterIndex, thermalControllerIndex, ref fanSpeedInfo)
                : AmdDisplayLibrary32NativeMethods.ADL2_Overdrive5_FanSpeedInfo_Get(context, adapterIndex, thermalControllerIndex, ref fanSpeedInfo);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_Overdrive5_FanSpeedToDefault_Set</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="thermalControllerIndex">The thermal controller index used by the operation.</param>
        /// <returns>The value produced by ADL2 Overdrive5 fan speed to default set.</returns>
        public static AmdDisplayLibraryStatus ADL2_Overdrive5_FanSpeedToDefault_Set(
            IntPtr context,
            int adapterIndex,
            int thermalControllerIndex)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_Overdrive5_FanSpeedToDefault_Set(context, adapterIndex, thermalControllerIndex)
                : AmdDisplayLibrary32NativeMethods.ADL2_Overdrive5_FanSpeedToDefault_Set(context, adapterIndex, thermalControllerIndex);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_Overdrive5_Temperature_Get</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="thermalControllerIndex">The thermal controller index used by the operation.</param>
        /// <param name="temperature">The temperature used by the operation.</param>
        /// <returns>The value produced by ADL2 Overdrive5 temperature get.</returns>
        public static AmdDisplayLibraryStatus ADL2_Overdrive5_Temperature_Get(
            IntPtr context,
            int adapterIndex,
            int thermalControllerIndex,
            ref AmdDisplayLibraryTemperature temperature)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_Overdrive5_Temperature_Get(context, adapterIndex, thermalControllerIndex, ref temperature)
                : AmdDisplayLibrary32NativeMethods.ADL2_Overdrive5_Temperature_Get(context, adapterIndex, thermalControllerIndex, ref temperature);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_Overdrive6_CurrentPower_Get</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="powerType">The power type used by the operation.</param>
        /// <param name="currentValue">The current value used by the operation.</param>
        /// <returns>The value produced by ADL2 Overdrive6 current power get.</returns>
        public static AmdDisplayLibraryStatus ADL2_Overdrive6_CurrentPower_Get(
            IntPtr context,
            int adapterIndex,
            AmdDisplayLibraryPowerType powerType,
            ref int currentValue)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_Overdrive6_CurrentPower_Get(context, adapterIndex, powerType, ref currentValue)
                : AmdDisplayLibrary32NativeMethods.ADL2_Overdrive6_CurrentPower_Get(context, adapterIndex, powerType, ref currentValue);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_Overdrive8_Current_Setting_Get</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="currentSetting">The current setting used by the operation.</param>
        /// <returns>The value produced by ADL2 overdrive 8 current setting get.</returns>
        public static AmdDisplayLibraryStatus ADL2_Overdrive8_Current_Setting_Get(
            IntPtr context,
            int adapterIndex,
            IntPtr currentSetting)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_Overdrive8_Current_Setting_Get(context, adapterIndex, currentSetting)
                : AmdDisplayLibrary32NativeMethods.ADL2_Overdrive8_Current_Setting_Get(context, adapterIndex, currentSetting);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_Overdrive8_Init_Setting_Get</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="initSetting">The init setting used by the operation.</param>
        /// <returns>The value produced by ADL2 overdrive 8 init setting get.</returns>
        public static AmdDisplayLibraryStatus ADL2_Overdrive8_Init_Setting_Get(
            IntPtr context,
            int adapterIndex,
            IntPtr initSetting)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_Overdrive8_Init_Setting_Get(context, adapterIndex, initSetting)
                : AmdDisplayLibrary32NativeMethods.ADL2_Overdrive8_Init_Setting_Get(context, adapterIndex, initSetting);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_OverdriveN_Capabilities_Get</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="capabilities">The capabilities used by the operation.</param>
        /// <returns>The value produced by ADL2 overdrive N capabilities get.</returns>
        public static AmdDisplayLibraryStatus ADL2_OverdriveN_Capabilities_Get(
            IntPtr context,
            int adapterIndex,
            IntPtr capabilities)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_OverdriveN_Capabilities_Get(context, adapterIndex, capabilities)
                : AmdDisplayLibrary32NativeMethods.ADL2_OverdriveN_Capabilities_Get(context, adapterIndex, capabilities);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_OverdriveN_CapabilitiesX2_Get</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="capabilities">The capabilities used by the operation.</param>
        /// <returns>The value produced by ADL2 overdrive N capabilities X 2 get.</returns>
        public static AmdDisplayLibraryStatus ADL2_OverdriveN_CapabilitiesX2_Get(
            IntPtr context,
            int adapterIndex,
            IntPtr capabilities)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_OverdriveN_CapabilitiesX2_Get(context, adapterIndex, capabilities)
                : AmdDisplayLibrary32NativeMethods.ADL2_OverdriveN_CapabilitiesX2_Get(context, adapterIndex, capabilities);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_OverdriveN_MemoryClocks_Get</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="performanceLevels">The performance levels used by the operation.</param>
        /// <returns>The value produced by ADL2 overdrive N memory clocks get.</returns>
        public static AmdDisplayLibraryStatus ADL2_OverdriveN_MemoryClocks_Get(
            IntPtr context,
            int adapterIndex,
            IntPtr performanceLevels)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_OverdriveN_MemoryClocks_Get(context, adapterIndex, performanceLevels)
                : AmdDisplayLibrary32NativeMethods.ADL2_OverdriveN_MemoryClocks_Get(context, adapterIndex, performanceLevels);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_OverdriveN_MemoryClocksX2_Get</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="performanceLevels">The performance levels used by the operation.</param>
        /// <returns>The value produced by ADL2 overdrive N memory clocks X 2 get.</returns>
        public static AmdDisplayLibraryStatus ADL2_OverdriveN_MemoryClocksX2_Get(
            IntPtr context,
            int adapterIndex,
            IntPtr performanceLevels)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_OverdriveN_MemoryClocksX2_Get(context, adapterIndex, performanceLevels)
                : AmdDisplayLibrary32NativeMethods.ADL2_OverdriveN_MemoryClocksX2_Get(context, adapterIndex, performanceLevels);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_OverdriveN_PerformanceStatus_Get</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="performanceStatus">When this method returns, contains the performance status result.</param>
        /// <returns>The value produced by ADL2 overdrive N performance status get.</returns>
        public static AmdDisplayLibraryStatus ADL2_OverdriveN_PerformanceStatus_Get(
            IntPtr context,
            int adapterIndex,
            out AmdDisplayLibraryPerformanceStatus performanceStatus)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_OverdriveN_PerformanceStatus_Get(context, adapterIndex, out performanceStatus)
                : AmdDisplayLibrary32NativeMethods.ADL2_OverdriveN_PerformanceStatus_Get(context, adapterIndex, out performanceStatus);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_OverdriveN_SystemClocks_Get</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="performanceLevels">The performance levels used by the operation.</param>
        /// <returns>The value produced by ADL2 overdrive N system clocks get.</returns>
        public static AmdDisplayLibraryStatus ADL2_OverdriveN_SystemClocks_Get(
            IntPtr context,
            int adapterIndex,
            IntPtr performanceLevels)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_OverdriveN_SystemClocks_Get(context, adapterIndex, performanceLevels)
                : AmdDisplayLibrary32NativeMethods.ADL2_OverdriveN_SystemClocks_Get(context, adapterIndex, performanceLevels);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_OverdriveN_SystemClocksX2_Get</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="performanceLevels">The performance levels used by the operation.</param>
        /// <returns>The value produced by ADL2 overdrive N system clocks X 2 get.</returns>
        public static AmdDisplayLibraryStatus ADL2_OverdriveN_SystemClocksX2_Get(
            IntPtr context,
            int adapterIndex,
            IntPtr performanceLevels)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_OverdriveN_SystemClocksX2_Get(context, adapterIndex, performanceLevels)
                : AmdDisplayLibrary32NativeMethods.ADL2_OverdriveN_SystemClocksX2_Get(context, adapterIndex, performanceLevels);
        }

        /// <summary>
        /// Invokes the native <c>ADL2_OverdriveN_Temperature_Get</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterIndex">The adapter index used by the operation.</param>
        /// <param name="temperatureType">The temperature type used by the operation.</param>
        /// <param name="temperature">The temperature used by the operation.</param>
        /// <returns>The value produced by ADL2 overdrive N temperature get.</returns>
        public static AmdDisplayLibraryStatus ADL2_OverdriveN_Temperature_Get(
            IntPtr context,
            int adapterIndex,
            AmdDisplayLibraryTemperatureType temperatureType,
            ref int temperature)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_OverdriveN_Temperature_Get(context, adapterIndex, temperatureType, ref temperature)
                : AmdDisplayLibrary32NativeMethods.ADL2_OverdriveN_Temperature_Get(context, adapterIndex, temperatureType, ref temperature);
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads adapter information into a caller-provided buffer.
        /// </summary>
        /// <param name="adapterInfo">Receives the native adapter structures.</param>
        /// <param name="size">The destination buffer size in bytes.</param>
        /// <returns>The AMD Display Library status.</returns>
        private static AmdDisplayLibraryStatus ADL_Adapter_AdapterInfo_Get(IntPtr adapterInfo, int size)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL_Adapter_AdapterInfo_Get(adapterInfo, size)
                : AmdDisplayLibrary32NativeMethods.ADL_Adapter_AdapterInfo_Get(adapterInfo, size);
        }

        /// <summary>
        /// Resolves the PCI vendor ID from the adapter's reported identifiers.
        /// </summary>
        /// <param name="info">The info used by the operation.</param>
        /// <returns>The resolved vendor ID value.</returns>
        private static int ResolveVendorID(AmdDisplayLibraryAdapterInfo info)
        {
            var deviceID = info.UDID + " " + info.PNPString;
            var match    = Regex.Match(deviceID, "VEN_([A-Fa-f0-9]{1,4})&", RegexOptions.IgnoreCase);

            if (match.Success)
            {
                return Convert.ToInt32(match.Groups[1].Value, 16);
            }

            return info.VendorID == LegacyAMDVendorID ? VendorID : info.VendorID;
        }

        /// <summary>
        /// Invokes the native <c>ADL2_Adapter_AdapterInfo_Get</c> function.
        /// </summary>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="adapterInfo">The adapter info used by the operation.</param>
        /// <param name="size">The size used by the operation.</param>
        /// <returns>The value produced by ADL2 adapter adapter info get.</returns>
        private static AmdDisplayLibraryStatus ADL2_Adapter_AdapterInfo_Get(IntPtr context, IntPtr adapterInfo, int size)
        {
            return Environment.Is64BitProcess
                ? AmdDisplayLibrary64NativeMethods.ADL2_Adapter_AdapterInfo_Get(context, adapterInfo, size)
                : AmdDisplayLibrary32NativeMethods.ADL2_Adapter_AdapterInfo_Get(context, adapterInfo, size);
        }

        #endregion

    }
}
