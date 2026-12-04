// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Intel.Enums;
using BlackSharp.Hardware.GPU.Interop.Intel.Structures;

namespace BlackSharp.Hardware.GPU.Interop.Intel
{
    /// <summary>
    /// Describes the Intel system-management operations required by the sensor reader.
    /// </summary>
    internal interface IIntelGpuSystemManagementApi
    {
        /// <summary>
        /// Gets the GPU device handles exposed by the native API.
        /// </summary>
        IntPtr[] GetDeviceHandles();

        /// <summary>
        /// Attempts to execute the TryGetDeviceState native GPU operation.
        /// </summary>
        bool TryGetDeviceState(IntPtr device, out IntelSystemManagementDeviceState state);

        /// <summary>
        /// Attempts to execute the TryGetEngineActivity native GPU operation.
        /// </summary>
        bool TryGetEngineActivity(IntPtr handle, out IntelSystemManagementEngineStats stats);

        /// <summary>
        /// Attempts to execute the TryGetEngineHandles native GPU operation.
        /// </summary>
        bool TryGetEngineHandles(IntPtr device, out IntelSystemManagementEngineHandleInfo[] engineHandles);

        /// <summary>
        /// Attempts to execute the TryGetFanHandles native GPU operation.
        /// </summary>
        bool TryGetFanHandles(IntPtr device, out IntPtr[] fanHandles);

        /// <summary>
        /// Attempts to execute the TryGetFanState native GPU operation.
        /// </summary>
        bool TryGetFanState(IntPtr handle, IntelSystemManagementFanSpeedUnits units, out int speed);

        /// <summary>
        /// Attempts to execute the TryGetFirmwareHandles native GPU operation.
        /// </summary>
        bool TryGetFirmwareHandles(IntPtr device, out IntPtr[] firmwareHandles);

        /// <summary>
        /// Attempts to execute the TryGetFirmwareProperties native GPU operation.
        /// </summary>
        bool TryGetFirmwareProperties(IntPtr handle, out IntelSystemManagementFirmwareProperties properties);

        /// <summary>
        /// Attempts to execute the TryGetFrequencyHandles native GPU operation.
        /// </summary>
        bool TryGetFrequencyHandles(IntPtr device, out IntelSystemManagementFrequencyHandleInfo[] frequencyHandles);

        /// <summary>
        /// Attempts to execute the TryGetFrequencyState native GPU operation.
        /// </summary>
        bool TryGetFrequencyState(IntPtr handle, out IntelSystemManagementFrequencyState state);

        /// <summary>
        /// Attempts to execute the TryGetMemoryBandwidth native GPU operation.
        /// </summary>
        bool TryGetMemoryBandwidth(IntPtr handle, out IntelSystemManagementMemoryBandwidth bandwidth);

        /// <summary>
        /// Attempts to execute the TryGetMemoryHandles native GPU operation.
        /// </summary>
        bool TryGetMemoryHandles(IntPtr device, out IntPtr[] memoryHandles);

        /// <summary>
        /// Attempts to execute the TryGetMemoryState native GPU operation.
        /// </summary>
        bool TryGetMemoryState(IntPtr handle, out IntelSystemManagementMemoryState state);

        /// <summary>
        /// Attempts to execute the TryGetPciProperties native GPU operation.
        /// </summary>
        bool TryGetPciProperties(IntPtr device, out IntelSystemManagementPciProperties properties);

        /// <summary>
        /// Attempts to execute the TryGetPciState native GPU operation.
        /// </summary>
        bool TryGetPciState(IntPtr device, out IntelSystemManagementPciState state);

        /// <summary>
        /// Attempts to execute the TryGetPowerEnergyCounter native GPU operation.
        /// </summary>
        bool TryGetPowerEnergyCounter(IntPtr handle, out IntelSystemManagementPowerEnergyCounter counter);

        /// <summary>
        /// Attempts to execute the TryGetPowerHandles native GPU operation.
        /// </summary>
        bool TryGetPowerHandles(IntPtr device, out IntPtr[] powerHandles);

        /// <summary>
        /// Attempts to execute the TryGetPsuHandles native GPU operation.
        /// </summary>
        bool TryGetPsuHandles(IntPtr device, out IntPtr[] psuHandles);

        /// <summary>
        /// Attempts to execute the TryGetPsuProperties native GPU operation.
        /// </summary>
        bool TryGetPsuProperties(IntPtr handle, out IntelSystemManagementPowerSupplyProperties properties);

        /// <summary>
        /// Attempts to execute the TryGetPsuState native GPU operation.
        /// </summary>
        bool TryGetPsuState(IntPtr handle, out IntelSystemManagementPowerSupplyState state);

        /// <summary>
        /// Attempts to execute the TryGetTemperatureHandles native GPU operation.
        /// </summary>
        bool TryGetTemperatureHandles(IntPtr device, out IntelSystemManagementTemperatureHandleInfo[] temperatureHandles);

        /// <summary>
        /// Attempts to execute the TryGetTemperatureState native GPU operation.
        /// </summary>
        bool TryGetTemperatureState(IntPtr handle, out double temperature);
    }

}
