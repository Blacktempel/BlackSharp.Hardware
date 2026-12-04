// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Nvidia.Enums;
using BlackSharp.Hardware.GPU.Interop.Nvidia.Structures;
using BlackSharp.Hardware.GPU.Models.Nvidia;
using System.Runtime.InteropServices;
using System.Text;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Delegates
{
    /// <summary>
    /// Contains delegate definitions used by the NVIDIA GPU interop layer.
    /// </summary>
    internal static class NvidiaGpuDelegates
    {
        #region Delegates

        /// <summary>
        /// Represents the callback used to process enum physical gpus.
        /// </summary>
        /// <param name="gpuHandles">The GPU handles used by the operation.</param>
        /// <param name="gpuCount">When this method returns, contains the GPU count result.</param>
        /// <returns>The enum physical gpus delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuEnumPhysicalGpusDelegate([Out] NvidiaPhysicalGpuHandle[] gpuHandles, out int gpuCount);

        /// <summary>
        /// Represents the callback used to process get all clock frequencies.
        /// </summary>
        /// <param name="gpuHandle">The GPU handle used by the operation.</param>
        /// <param name="clockFrequencies">The clock frequencies used by the operation.</param>
        /// <returns>The get all clock frequencies delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuGetAllClockFrequenciesDelegate(
            NvidiaPhysicalGpuHandle gpuHandle,
            ref NvidiaGpuClockFrequencies clockFrequencies);

        /// <summary>
        /// Represents the callback used to process get architecture info.
        /// </summary>
        /// <param name="gpuHandle">The GPU handle used by the operation.</param>
        /// <param name="architectureInfo">The architecture info used by the operation.</param>
        /// <returns>The get architecture info delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuGetArchitectureInfoDelegate(
            NvidiaPhysicalGpuHandle gpuHandle,
            ref NvidiaGpuArchitectureInfo architectureInfo);

        /// <summary>
        /// Represents the callback used to process get bus ID.
        /// </summary>
        /// <param name="gpuHandle">The GPU handle used by the operation.</param>
        /// <param name="busID">When this method returns, contains the bus ID result.</param>
        /// <returns>The get bus ID delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuGetBusIDDelegate(NvidiaPhysicalGpuHandle gpuHandle, out uint busID);

        /// <summary>
        /// Represents the callback used to process get cooler settings.
        /// </summary>
        /// <param name="gpuHandle">The GPU handle used by the operation.</param>
        /// <param name="coolerTarget">The cooler target used by the operation.</param>
        /// <param name="coolerSettings">The cooler settings used by the operation.</param>
        /// <returns>The get cooler settings delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuGetCoolerSettingsDelegate(
            NvidiaPhysicalGpuHandle gpuHandle,
            NvidiaCoolerTarget coolerTarget,
            ref NvidiaCoolerSettings coolerSettings);

        /// <summary>
        /// Represents the callback used to process get dynamic pstates info ex.
        /// </summary>
        /// <param name="gpuHandle">The GPU handle used by the operation.</param>
        /// <param name="pStates">The p states used by the operation.</param>
        /// <returns>The get dynamic pstates info ex delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuGetDynamicPstatesInfoExDelegate(
            NvidiaPhysicalGpuHandle gpuHandle,
            ref NvidiaDynamicPStatesInfo pStates);

        /// <summary>
        /// Represents the callback used to process get fan coolers control.
        /// </summary>
        /// <param name="gpuHandle">The GPU handle used by the operation.</param>
        /// <param name="fanCoolerControl">The fan cooler control used by the operation.</param>
        /// <returns>The get fan coolers control delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuGetFanCoolersControlDelegate(
            NvidiaPhysicalGpuHandle gpuHandle,
            ref NvidiaFanCoolerControl fanCoolerControl);

        /// <summary>
        /// Represents the callback used to process get fan coolers status.
        /// </summary>
        /// <param name="gpuHandle">The GPU handle used by the operation.</param>
        /// <param name="fanCoolersStatus">The fan coolers status used by the operation.</param>
        /// <returns>The get fan coolers status delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuGetFanCoolersStatusDelegate(
            NvidiaPhysicalGpuHandle gpuHandle,
            ref NvidiaFanCoolersStatus fanCoolersStatus);

        /// <summary>
        /// Represents the callback used to process get full name.
        /// </summary>
        /// <param name="gpuHandle">The GPU handle used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The get full name delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuGetFullNameDelegate(NvidiaPhysicalGpuHandle gpuHandle, StringBuilder name);

        /// <summary>
        /// Represents the callback used to process get memory info ex.
        /// </summary>
        /// <param name="gpuHandle">The GPU handle used by the operation.</param>
        /// <param name="memoryInfo">The memory info used by the operation.</param>
        /// <returns>The get memory info ex delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuGetMemoryInfoExDelegate(NvidiaPhysicalGpuHandle gpuHandle, ref NvidiaMemoryInfoEx memoryInfo);

        /// <summary>
        /// Represents the callback used to process get PCI identifiers.
        /// </summary>
        /// <param name="gpuHandle">The GPU handle used by the operation.</param>
        /// <param name="deviceID">When this method returns, contains the device ID result.</param>
        /// <param name="subsystemID">When this method returns, contains the subsystem ID result.</param>
        /// <param name="revisionID">When this method returns, contains the revision ID result.</param>
        /// <param name="externalDeviceID">When this method returns, contains the external device ID result.</param>
        /// <returns>The get PCI identifiers delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuGetPciIdentifiersDelegate(
            NvidiaPhysicalGpuHandle gpuHandle,
            out uint deviceID,
            out uint subsystemID,
            out uint revisionID,
            out uint externalDeviceID);

        /// <summary>
        /// Represents the callback used to process get power topology.
        /// </summary>
        /// <param name="gpuHandle">The GPU handle used by the operation.</param>
        /// <param name="powerTopology">The power topology used by the operation.</param>
        /// <returns>The get power topology delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuGetPowerTopologyDelegate(
            NvidiaPhysicalGpuHandle gpuHandle,
            ref NvidiaPowerTopology powerTopology);

        /// <summary>
        /// Queries the GPU power-policy domain information.
        /// </summary>
        /// <param name="gpuHandle">The GPU handle used by the operation.</param>
        /// <param name="policyInfo">The input and output policy buffer.</param>
        /// <returns>The native query status.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuGetPowerPolicyInfoDelegate(NvidiaPhysicalGpuHandle gpuHandle, [In, Out] byte[] policyInfo);

        /// <summary>
        /// Queries current measurements for the selected GPU power-policy domains.
        /// </summary>
        /// <param name="gpuHandle">The GPU handle used by the operation.</param>
        /// <param name="measurements">The input and output measurement buffer.</param>
        /// <returns>The native query status.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuGetPowerPolicyMeasurementsDelegate(NvidiaPhysicalGpuHandle gpuHandle, [In, Out] byte[] measurements);

        /// <summary>
        /// Queries a versioned GPU telemetry packet.
        /// </summary>
        /// <param name="gpuHandle">The native GPU handle.</param>
        /// <param name="packet">The versioned input and output buffer.</param>
        /// <returns>The native query status.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuGetTelemetryDelegate(NvidiaPhysicalGpuHandle gpuHandle, [In, Out] byte[] packet);

        /// <summary>
        /// Represents the callback used to process get tach reading.
        /// </summary>
        /// <param name="gpuHandle">The GPU handle used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns>The get tach reading delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuGetTachReadingDelegate(NvidiaPhysicalGpuHandle gpuHandle, out int value);

        /// <summary>
        /// Represents the callback used to process get thermal sensors.
        /// </summary>
        /// <param name="gpuHandle">The GPU handle used by the operation.</param>
        /// <param name="thermalSensors">The thermal sensors used by the operation.</param>
        /// <returns>The get thermal sensors delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuGetThermalSensorsDelegate(
            NvidiaPhysicalGpuHandle gpuHandle,
            ref NvidiaThermalSensors thermalSensors);

        /// <summary>
        /// Represents the callback used to process get thermal settings.
        /// </summary>
        /// <param name="gpuHandle">The GPU handle used by the operation.</param>
        /// <param name="sensorIndex">The sensor index used by the operation.</param>
        /// <param name="thermalSettings">The thermal settings used by the operation.</param>
        /// <returns>The get thermal settings delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuGetThermalSettingsDelegate(
            NvidiaPhysicalGpuHandle gpuHandle,
            int sensorIndex,
            ref NvidiaThermalSettings thermalSettings);

        /// <summary>
        /// Represents the callback used to process get usages.
        /// </summary>
        /// <param name="gpuHandle">The GPU handle used by the operation.</param>
        /// <param name="usages">The usages used by the operation.</param>
        /// <returns>The get usages delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuGetUsagesDelegate(NvidiaPhysicalGpuHandle gpuHandle, ref NvidiaUsages usages);

        /// <summary>
        /// Represents the callback used to process get volt rails status.
        /// </summary>
        /// <param name="gpuHandle">The GPU handle used by the operation.</param>
        /// <param name="status">The status used by the operation.</param>
        /// <returns>The get volt rails status delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuGetVoltRailsStatusDelegate(
            NvidiaPhysicalGpuHandle gpuHandle,
            ref NvidiaVoltRailsStatus status);

        /// <summary>
        /// Represents the callback used to process I2C read.
        /// </summary>
        /// <param name="gpuHandle">The GPU handle used by the operation.</param>
        /// <param name="i2CInfo">The I2C info used by the operation.</param>
        /// <returns>The I2C read delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuI2CReadDelegate(NvidiaPhysicalGpuHandle gpuHandle, ref NvidiaGpuI2CInfo i2CInfo);

        /// <summary>
        /// Represents the callback used to process I2C read ex.
        /// </summary>
        /// <param name="gpuHandle">The GPU handle used by the operation.</param>
        /// <param name="i2CInfo">The I2C info used by the operation.</param>
        /// <param name="bytesRead">The bytes read used by the operation.</param>
        /// <returns>The I2C read ex delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuI2CReadExDelegate(
            NvidiaPhysicalGpuHandle gpuHandle,
            ref NvidiaGpuI2CInfo i2CInfo,
            ref uint bytesRead);

        /// <summary>
        /// Represents a callback that initializes the requested operation.
        /// </summary>
        /// <returns>The initialize delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuInitializeDelegate();

        /// <summary>
        /// Represents the callback used to process measure clock counter.
        /// </summary>
        /// <param name="gpuHandle">The GPU handle used by the operation.</param>
        /// <param name="measurement">The measurement used by the operation.</param>
        /// <returns>The measure clock counter delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuMeasureClockCounterDelegate(
            NvidiaPhysicalGpuHandle gpuHandle,
            ref NvidiaClockCounterMeasurement measurement);

        /// <summary>
        /// Represents the exported NVAPI interface resolver.
        /// </summary>
        /// <param name="interfaceID">The versioned interface identifier.</param>
        /// <returns>The resolved function pointer, or zero when unavailable.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate IntPtr NvidiaGpuQueryInterfaceDelegate(uint interfaceID);

        /// <summary>
        /// Represents the callback used to process set cooler levels.
        /// </summary>
        /// <param name="gpuHandle">The GPU handle used by the operation.</param>
        /// <param name="coolerIndex">The cooler index used by the operation.</param>
        /// <param name="coolerLevels">The cooler levels used by the operation.</param>
        /// <returns>The set cooler levels delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuSetCoolerLevelsDelegate(
            NvidiaPhysicalGpuHandle gpuHandle,
            uint coolerIndex,
            ref NvidiaCoolerLevels coolerLevels);

        /// <summary>
        /// Represents the callback used to process set fan coolers control.
        /// </summary>
        /// <param name="gpuHandle">The GPU handle used by the operation.</param>
        /// <param name="fanCoolerControl">The fan cooler control used by the operation.</param>
        /// <returns>The set fan coolers control delegate result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuSetFanCoolersControlDelegate(
            NvidiaPhysicalGpuHandle gpuHandle,
            ref NvidiaFanCoolerControl fanCoolerControl);

        /// <summary>
        /// Represents the native NVAPI unload entry point.
        /// </summary>
        /// <returns>The native result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate NvidiaStatus NvidiaGpuUnloadDelegate();

        #endregion
    }
}
