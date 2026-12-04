// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Nvidia.Enums;
using BlackSharp.Hardware.GPU.Interop.Nvidia.Structures;
using System.Runtime.InteropServices;
using System.Text;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Delegates
{
    /// <summary>
    /// Contains delegate definitions used by the NVIDIA Management Library interop layer.
    /// </summary>
    internal static class NvidiaManagementLibraryDelegates
    {
        #region Delegates

        /// <summary>
        /// Represents the callback used to process get clock info.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="type">The type used by the operation.</param>
        /// <param name="megahertz">When this method returns, contains the megahertz result.</param>
        /// <returns>The get clock info delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaManagementLibraryResult NvidiaManagementLibraryGetClockInfoDelegate(
            NvidiaManagementLibraryDeviceHandle device,
            NvidiaManagementLibraryClockType type,
            out uint megahertz);

        /// <summary>
        /// Represents the callback used to process get device by index.
        /// </summary>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="device">When this method returns, contains the device result.</param>
        /// <returns>The get device by index delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaManagementLibraryResult NvidiaManagementLibraryGetDeviceByIndexDelegate(
            int index,
            out NvidiaManagementLibraryDeviceHandle device);

        /// <summary>
        /// Represents the callback used to process get device by PCI bus ID.
        /// </summary>
        /// <param name="pciBusID">The PCI bus identifier.</param>
        /// <param name="device">When this method returns, contains the device result.</param>
        /// <returns>The get device by PCI bus ID delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaManagementLibraryResult NvidiaManagementLibraryGetDeviceByPciBusIDDelegate(
            [MarshalAs(UnmanagedType.LPStr)] string pciBusID,
            out NvidiaManagementLibraryDeviceHandle device);

        /// <summary>
        /// Represents the callback used to process get device name.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <returns>The get device name delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaManagementLibraryResult NvidiaManagementLibraryGetDeviceNameDelegate(
            NvidiaManagementLibraryDeviceHandle device,
            StringBuilder name,
            uint length);

        /// <summary>
        /// Reads one or more device-specific NVML field values.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="count">The number of field values to read.</param>
        /// <param name="value">The first field value in the native array.</param>
        /// <returns>The native query result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaManagementLibraryResult NvidiaManagementLibraryGetFieldValuesDelegate(
            NvidiaManagementLibraryDeviceHandle device,
            int count,
            ref NvidiaManagementLibraryFieldValue value);

        /// <summary>
        /// Represents the callback used to process get fan control policy.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <param name="policy">When this method returns, contains the policy result.</param>
        /// <returns>The get fan control policy delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaManagementLibraryResult NvidiaManagementLibraryGetFanControlPolicyDelegate(
            NvidiaManagementLibraryDeviceHandle device,
            uint fanIndex,
            out NvidiaManagementLibraryFanControlPolicy policy);

        /// <summary>
        /// Reads the fan duty reported for a device.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="percent">Receives the fan duty percentage.</param>
        /// <returns>The native query result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaManagementLibraryResult NvidiaManagementLibraryGetFanSpeedDelegate(
            NvidiaManagementLibraryDeviceHandle device,
            out uint percent);

        /// <summary>
        /// Represents the callback used to process get fan speed V 2.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <param name="percent">When this method returns, contains the percent result.</param>
        /// <returns>The get fan speed V 2 delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaManagementLibraryResult NvidiaManagementLibraryGetFanSpeedV2Delegate(
            NvidiaManagementLibraryDeviceHandle device,
            uint fanIndex,
            out uint percent);

        /// <summary>
        /// Reads the intended operating speed of an indexed fan in RPM.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="fanSpeed">The versioned fan index and returned RPM.</param>
        /// <returns>The native query result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaManagementLibraryResult NvidiaManagementLibraryGetFanSpeedRPMDelegate(
            NvidiaManagementLibraryDeviceHandle device,
            ref NvidiaManagementLibraryFanSpeedInfo fanSpeed);

        /// <summary>
        /// Represents the callback used to process get memory info.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="memoryInfo">When this method returns, contains the memory info result.</param>
        /// <returns>The get memory info delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaManagementLibraryResult NvidiaManagementLibraryGetMemoryInfoDelegate(
            NvidiaManagementLibraryDeviceHandle device,
            out NvidiaManagementLibraryMemoryInfo memoryInfo);

        /// <summary>
        /// Represents the callback used to process get num fans.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="count">When this method returns, contains the count result.</param>
        /// <returns>The get num fans delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaManagementLibraryResult NvidiaManagementLibraryGetNumFansDelegate(
            NvidiaManagementLibraryDeviceHandle device,
            out uint count);

        /// <summary>
        /// Represents the callback used to process get PCIe throughput.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="counter">The counter used by the operation.</param>
        /// <param name="kibibytesPerSecond">When this method returns, contains the kibibytes per second result.</param>
        /// <returns>The get PCIe throughput delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaManagementLibraryResult NvidiaManagementLibraryGetPcieThroughputDelegate(
            NvidiaManagementLibraryDeviceHandle device,
            NvidiaManagementLibraryPcieCounter counter,
            out uint kibibytesPerSecond);

        /// <summary>
        /// Represents the callback used to process get power usage.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="milliwatts">When this method returns, contains the milliwatts result.</param>
        /// <returns>The get power usage delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaManagementLibraryResult NvidiaManagementLibraryGetPowerUsageDelegate(
            NvidiaManagementLibraryDeviceHandle device,
            out uint milliwatts);

        /// <summary>
        /// Reads one GPU power-management limit in milliwatts.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="milliwatts">When this method returns, contains the limit in milliwatts.</param>
        /// <returns>The native query result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaManagementLibraryResult NvidiaManagementLibraryGetPowerLimitDelegate(
            NvidiaManagementLibraryDeviceHandle device,
            out uint milliwatts);

        /// <summary>
        /// Reads the inclusive range of configurable GPU power limits.
        /// </summary>
        /// <param name="device">The native device handle.</param>
        /// <param name="minimumMilliwatts">Receives the minimum in milliwatts.</param>
        /// <param name="maximumMilliwatts">Receives the maximum in milliwatts.</param>
        /// <returns>The native query result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaManagementLibraryResult NvidiaManagementLibraryGetPowerLimitConstraintsDelegate(
            NvidiaManagementLibraryDeviceHandle device,
            out uint minimumMilliwatts,
            out uint maximumMilliwatts);

        /// <summary>
        /// Represents the callback used to process get temperature.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="sensor">The sensor used by the operation.</param>
        /// <param name="temperature">When this method returns, contains the temperature result.</param>
        /// <returns>The get temperature delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaManagementLibraryResult NvidiaManagementLibraryGetTemperatureDelegate(
            NvidiaManagementLibraryDeviceHandle device,
            NvidiaManagementLibraryTemperatureSensor sensor,
            out uint temperature);

        /// <summary>
        /// Represents the callback used to process get utilization.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="utilization">When this method returns, contains the utilization result.</param>
        /// <returns>The get utilization delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaManagementLibraryResult NvidiaManagementLibraryGetUtilizationDelegate(
            NvidiaManagementLibraryDeviceHandle device,
            out NvidiaManagementLibraryUtilization utilization);

        /// <summary>
        /// Queries the utilization and sampling period of one video engine.
        /// </summary>
        /// <param name="device">The NVML device handle.</param>
        /// <param name="percent">Receives the utilization percentage.</param>
        /// <param name="samplingPeriodMicroseconds">Receives the sampling period in microseconds.</param>
        /// <returns>The native query result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaManagementLibraryResult NvidiaManagementLibraryGetVideoUtilizationDelegate(
            NvidiaManagementLibraryDeviceHandle device,
            out uint percent,
            out uint samplingPeriodMicroseconds);

        /// <summary>
        /// Represents a callback that initializes the requested operation.
        /// </summary>
        /// <returns>The initialize delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaManagementLibraryResult NvidiaManagementLibraryInitializeDelegate();

        /// <summary>
        /// Represents the callback used to process set default fan speed.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <returns>The set default fan speed delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaManagementLibraryResult NvidiaManagementLibrarySetDefaultFanSpeedDelegate(
            NvidiaManagementLibraryDeviceHandle device,
            uint fanIndex);

        /// <summary>
        /// Represents the callback used to process set fan speed.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <param name="percent">The percent used by the operation.</param>
        /// <returns>The set fan speed delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaManagementLibraryResult NvidiaManagementLibrarySetFanSpeedDelegate(
            NvidiaManagementLibraryDeviceHandle device,
            uint fanIndex,
            uint percent);

        /// <summary>
        /// Represents the native NVML shutdown entry point.
        /// </summary>
        /// <returns>The native result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaManagementLibraryResult NvidiaManagementLibraryShutdownDelegate();

        #endregion
    }
}
