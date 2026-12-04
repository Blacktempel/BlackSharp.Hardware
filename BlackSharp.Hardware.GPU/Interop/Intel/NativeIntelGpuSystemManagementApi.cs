// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Intel.Enums;
using BlackSharp.Hardware.GPU.Interop.Intel.Structures;
using System.Diagnostics.CodeAnalysis;

namespace BlackSharp.Hardware.GPU.Interop.Intel
{
    /// <summary>
    /// Forwards Intel system-management operations to the optional native driver library.
    /// </summary>
    [ExcludeFromCodeCoverage]
    internal sealed class NativeIntelGpuSystemManagementApi : IIntelGpuSystemManagementApi
    {
        /// <inheritdoc/>
        public IntPtr[] GetDeviceHandles() => IntelGpuSystemManagementNativeMethods.GetDeviceHandles();

        /// <inheritdoc/>
        public bool TryGetDeviceState(IntPtr device, out IntelSystemManagementDeviceState state) => IntelGpuSystemManagementNativeMethods.TryGetDeviceState(device, out state);

        /// <inheritdoc/>
        public bool TryGetEngineActivity(IntPtr handle, out IntelSystemManagementEngineStats stats) => IntelGpuSystemManagementNativeMethods.TryGetEngineActivity(handle, out stats);

        /// <inheritdoc/>
        public bool TryGetEngineHandles(IntPtr device, out IntelSystemManagementEngineHandleInfo[] engineHandles) => IntelGpuSystemManagementNativeMethods.TryGetEngineHandles(device, out engineHandles);

        /// <inheritdoc/>
        public bool TryGetFanHandles(IntPtr device, out IntPtr[] fanHandles) => IntelGpuSystemManagementNativeMethods.TryGetFanHandles(device, out fanHandles);

        /// <inheritdoc/>
        public bool TryGetFanState(IntPtr handle, IntelSystemManagementFanSpeedUnits units, out int speed) => IntelGpuSystemManagementNativeMethods.TryGetFanState(handle, units, out speed);

        /// <inheritdoc/>
        public bool TryGetFirmwareHandles(IntPtr device, out IntPtr[] firmwareHandles) => IntelGpuSystemManagementNativeMethods.TryGetFirmwareHandles(device, out firmwareHandles);

        /// <inheritdoc/>
        public bool TryGetFirmwareProperties(IntPtr handle, out IntelSystemManagementFirmwareProperties properties) => IntelGpuSystemManagementNativeMethods.TryGetFirmwareProperties(handle, out properties);

        /// <inheritdoc/>
        public bool TryGetFrequencyHandles(IntPtr device, out IntelSystemManagementFrequencyHandleInfo[] frequencyHandles) => IntelGpuSystemManagementNativeMethods.TryGetFrequencyHandles(device, out frequencyHandles);

        /// <inheritdoc/>
        public bool TryGetFrequencyState(IntPtr handle, out IntelSystemManagementFrequencyState state) => IntelGpuSystemManagementNativeMethods.TryGetFrequencyState(handle, out state);

        /// <inheritdoc/>
        public bool TryGetMemoryBandwidth(IntPtr handle, out IntelSystemManagementMemoryBandwidth bandwidth) => IntelGpuSystemManagementNativeMethods.TryGetMemoryBandwidth(handle, out bandwidth);

        /// <inheritdoc/>
        public bool TryGetMemoryHandles(IntPtr device, out IntPtr[] memoryHandles) => IntelGpuSystemManagementNativeMethods.TryGetMemoryHandles(device, out memoryHandles);

        /// <inheritdoc/>
        public bool TryGetMemoryState(IntPtr handle, out IntelSystemManagementMemoryState state) => IntelGpuSystemManagementNativeMethods.TryGetMemoryState(handle, out state);

        /// <inheritdoc/>
        public bool TryGetPciProperties(IntPtr device, out IntelSystemManagementPciProperties properties) => IntelGpuSystemManagementNativeMethods.TryGetPciProperties(device, out properties);

        /// <inheritdoc/>
        public bool TryGetPciState(IntPtr device, out IntelSystemManagementPciState state) => IntelGpuSystemManagementNativeMethods.TryGetPciState(device, out state);

        /// <inheritdoc/>
        public bool TryGetPowerEnergyCounter(IntPtr handle, out IntelSystemManagementPowerEnergyCounter counter) => IntelGpuSystemManagementNativeMethods.TryGetPowerEnergyCounter(handle, out counter);

        /// <inheritdoc/>
        public bool TryGetPowerHandles(IntPtr device, out IntPtr[] powerHandles) => IntelGpuSystemManagementNativeMethods.TryGetPowerHandles(device, out powerHandles);

        /// <inheritdoc/>
        public bool TryGetPsuHandles(IntPtr device, out IntPtr[] psuHandles) => IntelGpuSystemManagementNativeMethods.TryGetPsuHandles(device, out psuHandles);

        /// <inheritdoc/>
        public bool TryGetPsuProperties(IntPtr handle, out IntelSystemManagementPowerSupplyProperties properties) => IntelGpuSystemManagementNativeMethods.TryGetPsuProperties(handle, out properties);

        /// <inheritdoc/>
        public bool TryGetPsuState(IntPtr handle, out IntelSystemManagementPowerSupplyState state) => IntelGpuSystemManagementNativeMethods.TryGetPsuState(handle, out state);

        /// <inheritdoc/>
        public bool TryGetTemperatureHandles(IntPtr device, out IntelSystemManagementTemperatureHandleInfo[] temperatureHandles) => IntelGpuSystemManagementNativeMethods.TryGetTemperatureHandles(device, out temperatureHandles);

        /// <inheritdoc/>
        public bool TryGetTemperatureState(IntPtr handle, out double temperature) => IntelGpuSystemManagementNativeMethods.TryGetTemperatureState(handle, out temperature);
    }
}
